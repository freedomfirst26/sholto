using System.Threading;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Scratching;

/// <summary>
/// <see cref="ISoundDataProvider"/> over a single in-memory interleaved-stereo
/// float buffer that supports signed vinyl-style speed — the raw-path
/// equivalent of <see cref="StemMixDataProvider"/>'s varispeed read loop,
/// stripped down to one buffer / no stem gains / no loop wrap. Both read off
/// unity through the same <see cref="PolyphaseSincReader"/>.
///
/// Exists because SoundFlow's own <c>RawDataProvider</c> (used for
/// <see cref="Deck.Load"/>, the in-memory-but-pre-stems path) is <c>sealed</c>
/// in every method that matters (all its interface members are
/// <c>virtual sealed</c>) — there's no way to hang a speed knob off it. This
/// class replaces it on that load path so the top platter can scratch a
/// track before Separated stems land, not just after.
/// </summary>
public sealed class ScratchDataProvider : ISoundDataProvider, IVarispeedProvider
{
    // Not readonly: Dispose() nulls this out so the (up to ~92 MB) buffer can
    // be reclaimed by GC even if something else briefly holds a reference to
    // the provider itself. Mirrors StemMixDataProvider's Dispose contract.
    private float[]? _buffer;
    private readonly int _length;   // total interleaved-sample length (always even — stereo)
    private double _position;       // fractional source position in interleaved samples; written only by the audio thread, inside ReadBytes

    // Seek requests from other threads. Seek never touches _position: it parks
    // the clamped target here (Interlocked.Exchange) and ReadBytes takes it
    // once at the top of the next buffer, so a seek can't be overwritten by a
    // read that was already in flight. NoPendingSeek = nothing requested.
    // A later Seek before the next buffer simply replaces an earlier one.
    private const long NoPendingSeek = long.MinValue;
    private long _pendingSeek = NoPendingSeek;

    // Signed playback rate: 1.0 = unity forward, 0 = held, negative = reverse.
    // See StemMixDataProvider's identical field for the full rationale — the
    // two providers are read the same way by Deck via IVarispeedProvider.
    private float _speed = 1f;
    public void SetSpeed(float speed)
    {
        // Not a number is no speed: keep the last one. Once read, it would leave the position not a number too.
        if (float.IsNaN(speed)) return;
        Volatile.Write(ref _speed, speed);
    }

    // Key lock flag (1 = on), set lock-free from any thread; the audio thread
    // reads it once per buffer.
    private int _keyLock;
    public void SetKeyLock(bool on) => Volatile.Write(ref _keyLock, on ? 1 : 0);

    // Key shift in semitones, set lock-free from any thread; read once per buffer. _lastShift is what the
    // previous buffer played at (audio thread only), and _pitched the grain source it is heard through.
    private int _keyShift;
    private int _lastShift;
    private PitchedGrainSource? _pitched;   // let go with the track on Dispose
    public void SetKeyShift(int semitones) => Volatile.Write(ref _keyShift, semitones);

    /// <summary>The Key lock last asked for through <see cref="SetKeyLock"/> (what the deck wants, not
    /// whether this buffer stretched).</summary>
    internal bool KeyLockRequested => Volatile.Read(ref _keyLock) != 0;

    /// <summary>The speed last asked for through <see cref="SetSpeed"/>, before the top-speed clamp.</summary>
    internal float RequestedSpeed => Volatile.Read(ref _speed);

    // Key lock: the stretcher (one per provider), the track as its grain source
    // (nulled on Dispose with the buffer), and the speed range it stretches in
    // (KeyLockOptions.MinSpeed / MaxSpeed, read once here). _lastStretched is
    // whether the previous buffer took the stretched path; audio-thread only.
    private readonly IKeyLockStretcher _stretcher;
    private StereoBufferGrainSource? _grainSource;
    private readonly double _keyLockMinSpeed;
    private readonly double _keyLockMaxSpeed;
    private bool _lastStretched;

    // Fastest read speed either way (VarispeedOptions.MaxSpeed), read once in the
    // constructor; a requested speed beyond it is clamped once per buffer.
    private readonly float _maxSpeed;

    // The vinyl-speed read (windowed sinc) for every speed but a steady 1x; audio-thread only.
    private readonly PolyphaseSincReader _reader;

    // The (clamped) speed the previous buffer ended on; each buffer ramps from it
    // to the new speed. NaN until the first buffer, which starts at its own speed.
    // Audio-thread only.
    private float _lastSpeed = float.NaN;

    // Declick on Seek — identical scheme to StemMixDataProvider (see its
    // comment): crossfade from the last emitted sample into the new audio
    // over a few ms so a jog-driven Seek doesn't click.
    private const int FadeFrames = 256;
    private int _fadeRemaining;
    private float _lastOutL, _lastOutR;

    /// <summary>Provider at the default <see cref="VarispeedOptions"/>.</summary>
    public ScratchDataProvider(float[] stereoSamples, int sampleRate)
        : this(stereoSamples, sampleRate, Options.Create(new VarispeedOptions()))
    {
    }

    /// <summary>Provider with its own Key lock stretcher at the default <see cref="KeyLockOptions"/>.</summary>
    public ScratchDataProvider(float[] stereoSamples, int sampleRate, IOptions<VarispeedOptions> varispeedOptions)
        : this(stereoSamples, sampleRate, varispeedOptions,
            new KeyLockStretcher(Options.Create(new KeyLockOptions())), Options.Create(new KeyLockOptions()))
    {
    }

    /// <summary>Provider with its own vinyl-speed reader over a kernel built from <paramref name="varispeedOptions"/>.</summary>
    public ScratchDataProvider(float[] stereoSamples, int sampleRate, IOptions<VarispeedOptions> varispeedOptions,
        IKeyLockStretcher stretcher, IOptions<KeyLockOptions> keyLockOptions)
        : this(stereoSamples, sampleRate, varispeedOptions, stretcher, keyLockOptions,
            new PolyphaseSincReader(new SincKernel(varispeedOptions), varispeedOptions))
    {
    }

    public ScratchDataProvider(float[] stereoSamples, int sampleRate, IOptions<VarispeedOptions> varispeedOptions,
        IKeyLockStretcher stretcher, IOptions<KeyLockOptions> keyLockOptions, PolyphaseSincReader reader)
        : this(stereoSamples, stereoSamples?.Length ?? 0, sampleRate, varispeedOptions, stretcher, keyLockOptions, reader)
    {
    }

    /// <summary>Plays the first <paramref name="length"/> samples of <paramref name="stereoSamples"/> (a pooled buffer can be
    /// longer than its track).</summary>
    public ScratchDataProvider(float[] stereoSamples, int length, int sampleRate, IOptions<VarispeedOptions> varispeedOptions,
        IKeyLockStretcher stretcher, IOptions<KeyLockOptions> keyLockOptions, PolyphaseSincReader reader)
    {
        if (stereoSamples is null) throw new ArgumentNullException(nameof(stereoSamples));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, stereoSamples.Length);
        _buffer = stereoSamples;
        _length = length;
        SampleRate = sampleRate;
        _maxSpeed = (float)Math.Abs(varispeedOptions.Value.MaxSpeed);
        _stretcher = stretcher;
        _grainSource = new StereoBufferGrainSource(stereoSamples, length);
        _keyLockMinSpeed = keyLockOptions.Value.MinSpeed;
        _keyLockMaxSpeed = keyLockOptions.Value.MaxSpeed;
        _reader = reader;
        _pitched = new PitchedGrainSource(_grainSource, reader);
    }

    // — ISoundDataProvider —

    // A seek not yet applied by the audio thread is reported as the position,
    // so a caller reading Position straight after Seek sees its own target.
    public int Position
    {
        get
        {
            long pending = Volatile.Read(ref _pendingSeek);
            return pending != NoPendingSeek ? (int)pending : (int)Volatile.Read(ref _position);
        }
    }
    public int Length => _length;
    public bool CanSeek => true;
    public SampleFormat SampleFormat => SampleFormat.F32;
    public int SampleRate { get; set; }
    public bool IsDisposed { get; private set; }
    public SoundFormatInfo? FormatInfo => null;

    public event EventHandler<EventArgs>? EndOfStreamReached;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;

    public int ReadBytes(Span<float> buffer)
    {
        // Apply any seek requested since the last buffer. Taken exactly once;
        // this is the only place a Seek reaches _position, and it runs on the
        // audio thread, so _position has a single writer.
        long pendingSeek = Interlocked.Exchange(ref _pendingSeek, NoPendingSeek);
        bool seeked = pendingSeek != NoPendingSeek;
        if (seeked)
        {
            Volatile.Write(ref _position, (double)pendingSeek);
            Volatile.Write(ref _fadeRemaining, FadeFrames);
        }

        // Clamp to the reader's top speed, and ramp across this buffer from the
        // speed the last one ended on.
        float speed = Math.Clamp(Volatile.Read(ref _speed), -_maxSpeed, _maxSpeed);
        float startSpeed = float.IsNaN(_lastSpeed) ? speed : _lastSpeed;
        _lastSpeed = speed;
        var samples = _buffer;
        var grains = _grainSource;
        if (samples is null || grains is null) return 0;

        // Key lock: stretch whenever it is on, the speed is off unity and both
        // ends of this buffer's ramp are inside the stretch range. A seek or a
        // change of path forgets the stretcher's last grain and declicks.
        // A shifted key is stretched at unity too, and what the stretcher sees is the speed of the shifted source.
        int shift = Volatile.Read(ref _keyShift);
        var pitched = _pitched;
        if (pitched is null) return 0;
        if (shift != _lastShift) pitched.SetSemitones(shift);
        double pitch = shift == 0 ? 1.0 : pitched.Ratio;
        bool stretched = Volatile.Read(ref _keyLock) != 0
            && (shift != 0 || !(startSpeed == 1f && speed == 1f))
            && InKeyLockRange((float)(startSpeed / pitch)) && InKeyLockRange((float)(speed / pitch));
        if (seeked || stretched != _lastStretched || shift != _lastShift)
        {
            _lastShift = shift;
            _stretcher.Reset();
            Volatile.Write(ref _fadeRemaining, FadeFrames);
            _lastStretched = stretched;
        }

        int outFrames = buffer.Length / 2;
        int maxSrcFrame = (_length / 2) - 2; // forward reads stop here, as they always have
        double srcFrame = Volatile.Read(ref _position) / 2.0;
        int written;

        if (stretched)
        {
            // Pitch held, tempo moved: grains read near a playhead that advances
            // by exactly the speed per frame (see KeyLockStretcher).
            if (shift == 0)
            {
                written = _stretcher.Render(grains, buffer[..(outFrames * 2)], ref srcFrame, startSpeed, speed);
            }
            else
            {
                double pitchedFrame = srcFrame / pitch;
                written = _stretcher.Render(pitched, buffer[..(outFrames * 2)], ref pitchedFrame,
                    (float)(startSpeed / pitch), (float)(speed / pitch));
                srcFrame = pitchedFrame * pitch;
            }
        }
        else if (startSpeed == 1f && speed == 1f)
        {
            // Steady unity: snap to the frame and copy, so playback after any
            // excursion off 1x is bit-exact again (same fast path as the stem mix).
            // A fast fling into the end of the track lands a few frames past it: that is the end, not a read.
            int ipos = Math.Min((int)Volatile.Read(ref _position) & ~1, _length);
            int frames = Math.Clamp((_length - ipos) / 2, 0, outFrames);
            samples.AsSpan(ipos, frames * 2).CopyTo(buffer);
            srcFrame = (ipos / 2) + frames;
            written = frames;
        }
        else
        {
            // Any other speed (tempo fader, scratch, reverse, a ramp between them): the windowed-sinc read.
            // Reverse past the start of the track goes quiet and pins at 0 instead of signalling end-of-stream
            // (a real record runs out of groove; the user is still holding the platter); speed 0 re-emits the
            // same position, the parked-platter sound, and still returns a full chunk.
            written = _reader.Read(grains, buffer, outFrames, startSpeed, speed, 0, outFrames, ref srcFrame,
                maxSrcFrame, maxSrcFrame);
        }

        Volatile.Write(ref _position, srcFrame * 2.0);

        int producedSamples = written * 2;
        if (written == 0) EndOfStreamReached?.Invoke(this, EventArgs.Empty);
        ApplyFadeIn(buffer[..producedSamples]);
        return producedSamples;
    }

    private bool InKeyLockRange(float speed) => speed >= _keyLockMinSpeed && speed <= _keyLockMaxSpeed;

    public void Seek(int offset)
    {
        var clamped = Math.Clamp(offset, 0, _length);
        Interlocked.Exchange(ref _pendingSeek, clamped);
        PositionChanged?.Invoke(this, new PositionChangedEventArgs(clamped));
    }

    /// <summary>Crossfade out of the last output sample into the new audio
    /// whenever a Seek has armed the fade counter. Identical scheme to
    /// StemMixDataProvider.ApplyFadeIn.</summary>
    private void ApplyFadeIn(Span<float> samples)
    {
        int frames = samples.Length / 2;
        if (frames == 0) return;

        int fade = Volatile.Read(ref _fadeRemaining);
        if (fade > 0)
        {
            float lastL = _lastOutL, lastR = _lastOutR;
            for (int f = 0; f < frames && fade > 0; f++)
            {
                float t = 1f - (float)fade / FadeFrames;
                samples[f * 2]     = lastL + (samples[f * 2]     - lastL) * t;
                samples[f * 2 + 1] = lastR + (samples[f * 2 + 1] - lastR) * t;
                fade--;
            }
            Volatile.Write(ref _fadeRemaining, fade);
        }

        _lastOutL = samples[(frames - 1) * 2];
        _lastOutR = samples[(frames - 1) * 2 + 1];
    }

    public void Dispose()
    {
        IsDisposed = true;
        Volatile.Write(ref _buffer, null);
        Volatile.Write(ref _grainSource, null);
        Volatile.Write(ref _pitched, null);
    }
}
