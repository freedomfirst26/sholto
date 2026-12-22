using System.Diagnostics;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Threading;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using Sholto.App.Audio.Timing;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Output;

/// <summary>
/// Top-level 4-channel output component. Replaces "add each deck to the master
/// mixer": instead this single component is the device's source and it PULLS
/// each deck's post-EQ stereo (via the public <see cref="SoundComponent.Process"/>)
/// once per buffer, then composes the device output:
///
///   ch1-2 (master)     = Σ deck.postEq × deck.MasterGain   (channel × crossfade)
///   ch3-4 (headphones) = mix.Cue    × Σ deck.postEq × ((deck.CueActive ? 1 : 0) + (MASTER CUE ? deck.MasterGain : 0))
///                      + mix.Master × Σ deck.postEq × deck.MasterGain
///
/// Both buses are then scaled by the one deliberate headroom gain (<see cref="GainStagingOptions.HeadroomDb"/>) and each
/// goes through its own <see cref="PeakLimiter"/>, so nothing reaches the device above the ceiling. The router's own SoundFlow
/// pan stage is set to exactly unity (<see cref="SoundComponentUnityGainExtensions"/>).
///
/// where mix is the headphones MIX knob (<see cref="HeadphoneMix"/>): fully CUE is (1, 0), so only the
/// cued decks (pre-fader, PFL) reach the phones; fully MASTER is (0, 1), so only the master mix does.
///
/// The cue mix is written only when the device has ≥4 channels (the controller). On a
/// 2-channel device it degrades to master-only, exactly as before.
///
/// Why pull instead of graph fan-out: SoundFlow sums components, it does not let
/// one component's output land on specific output channels. Pulling each deck
/// here gives per-deck buffers we can place on master vs cue independently, and
/// the fader/crossfader now live on the master path only so the cue tap is
/// genuinely pre-fader.
/// </summary>
internal sealed class CueOutputRouter : SoundComponent
{
    // An array, not the IReadOnlyList handed in: a foreach over the interface boxes its enumerator on every callback.
    private readonly IMixSource[] _decks;
    // The one fixed gain on both buses (linear), and the limiter on each; null limiters (direct construction in tests) pass through.
    private readonly float _headroom;
    private readonly PeakLimiter? _masterLimiter;
    private readonly PeakLimiter? _cueLimiter;
    /// <summary>Handed each finished device buffer, on the audio thread (the mix recording's capture).</summary>
    private readonly IMasterTap _masterTap;
    // Deck stereo scratch, sized in the constructor so the first callbacks do not allocate; see GenerateAudio for the fallback.
    private float[] _scratch;
    private readonly IAudioThreadPromoter? _promoter;
    // Audio thread only: has this router's first callback announced its thread yet.
    private bool _announced;

    /// <summary>Measures every callback against its deadline (the buffer period) and the gaps between callbacks; null when timing is off
    /// (<see cref="AudioTimingOptions.Enabled"/>). Everything it touches from the audio thread is pre-allocated: no LINQ, no boxing, no
    /// locks, no allocation in <see cref="GenerateAudio"/>.</summary>
    private readonly ICallbackTimingRecorder? _timing;

    /// <summary>Stamped around every callback (always, not only when timing is on) so the UI can pair a deck position with the moment it
    /// was true. Two Volatile writes per callback; null in the offline renders.</summary>
    private readonly IAudioCallbackStamp? _stamp;

    /// <summary>MASTER CUE: when true the post-fader master mix is also summed
    /// into the headphone cue (ch3-4), so you can monitor what's going to the
    /// speakers in your phones. Written from the UI thread, read once per buffer
    /// on the audio thread — a torn bool isn't possible and a one-buffer delay
    /// is inaudible, so plain volatile suffices (same contract as Deck.CueActive).
    /// Initial value comes in via the constructor (see AudioEngine.Start, which
    /// rebuilds this router on every device switch and re-applies its own
    /// remembered value); AudioEngine.SetMasterCue also writes here directly
    /// while a router is live, so a toggle takes effect immediately.</summary>
    public volatile bool MasterCueActive;

    private HeadphoneMixGains _headphoneMix;

    /// <summary>The headphones MIX knob's two gains. Written from the control thread (AudioEngine), read once per buffer on the
    /// audio thread; one immutable reference, so the two gains always change together.</summary>
    public HeadphoneMixGains HeadphoneMix
    {
        get => Volatile.Read(ref _headphoneMix);
        set => Volatile.Write(ref _headphoneMix, value);
    }

    public CueOutputRouter(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, ICallbackTimingRecorder? timing, IMasterTap masterTap,
        bool masterCueActive = false, IAudioThreadPromoter? promoter = null, HeadphoneMixGains? headphoneMix = null,
        float headroom = 1f, PeakLimiter? masterLimiter = null, PeakLimiter? cueLimiter = null, IAudioCallbackStamp? stamp = null)
        : base(engine, format)
    {
        _stamp = stamp;
        // SoundFlow would take 3 dB off whatever this returns (its centre pan law); headroom is chosen on purpose above instead.
        this.UseUnityGain();
        _headroom = headroom;
        _masterLimiter = masterLimiter;
        _cueLimiter = cueLimiter;
        // Without a knob position the phones carry the cue side only.
        _headphoneMix = headphoneMix ?? new HeadphoneMixGains(cue: 1f, master: 0f);
        _promoter = promoter;
        _timing = timing;
        _decks = [.. decks];
        _masterTap = masterTap;
        // Headroom for a device buffer of up to PreallocatedBufferSeconds (100 ms; the app asks for 20 ms periods), stereo.
        _scratch = new float[(int)(format.SampleRate * PreallocatedBufferSeconds) * 2];
        MasterCueActive = masterCueActive;
    }

    /// <summary>How much audio the scratch buffer is sized for up front. A larger device buffer still works: GenerateAudio grows it once.</summary>
    private const double PreallocatedBufferSeconds = 0.1;

    public override string Name { get; set; } = "CueOutputRouter";

    /// <summary>Copy of the callback timing, safe to call from any thread without perturbing the audio thread (the copy is allocated on
    /// the calling thread); null when timing is disabled.</summary>
    public AudioTimingSummary? GetTimingSummary() => _timing?.Summary();

    /// <summary>Records how long the callback that started at <paramref name="started"/> took. No-op when timing is off.</summary>
    private void FinishTiming(long started, int frames)
    {
        long now = Stopwatch.GetTimestamp();
        _timing?.Finished(started, now, frames);
        _stamp?.End(now);
    }
    protected override void GenerateAudio(Span<float> buffer, int channels) => Render(buffer, channels);

    /// <summary>The router's whole callback: pulls every deck, mixes both buses, applies the headroom and the limiters, feeds the
    /// tap. Allocates nothing (an array loop, not a boxed enumerator; scratch sized up front). SoundFlow's own
    /// <c>Process</c> around it still allocates one float[channels] per call on a 4-channel device (its multichannel pan law),
    /// outside Sholto's code.</summary>
    internal void Render(Span<float> buffer, int channels)
    {
        if (!_announced)
        {
            _announced = true;
            _promoter?.Announce();
        }
        _stamp?.Begin();
        int frames = channels > 0 ? buffer.Length / channels : 0;
        long started = 0;
        if (_timing is not null)
        {
            started = Stopwatch.GetTimestamp();
            _timing.Arrived(started, frames);
        }

        buffer.Clear();
        if (channels <= 0)
        {
            FinishTiming(started, frames);
            return;
        }

        int need = frames * 2; // deck output is stereo
        // Fallback only: the constructor sized this for any normal device buffer, so this allocates just for an oversized one.
        if (_scratch.Length < need) _scratch = new float[need];
        var stereo = _scratch.AsSpan(0, need);
        bool hasCue = channels >= 4;
        bool masterCue = MasterCueActive;   // read once per buffer
        var mix = HeadphoneMix;             // read once per buffer
        float cueSide = mix.Cue, masterSide = mix.Master;

        float headroom = _headroom;
        for (int d = 0; d < _decks.Length; d++)
        {
            var deck = _decks[d];
            // Pull this deck's post-EQ, full-level stereo (fader NOT applied —
            // the SoundPlayer runs at unity; MasterGain is applied below).
            stereo.Clear();
            deck.Component.Process(stereo, 2);

            float mg = deck.MasterGain;           // channel × crossfade
            float cue = deck.CueActive ? 1f : 0f; // PFL: full level, pre-fader
            // MASTER CUE: also fold this deck's post-fader master contribution
            // into the cue side, so the cue side carries the master mix. A
            // faded-down, un-cued deck (mg==0) still adds nothing — correct.
            if (masterCue) cue += mg;
            // Headphones MIX: the cue side and the master mix, blended. Each end multiplies the other side
            // by exactly 0, so fully CUE has no master in it and fully MASTER no pre-fader cue.
            float cg = cue * cueSide + mg * masterSide;
            // The meter reads what this deck puts on the master bus, headroom included (before the limiter).
            if (mg > 0f) deck.ReportPostFaderPeak(MaxAbs(stereo) * mg * headroom);
            if (mg == 0f && cg == 0f) continue;

            MixDeckInto(buffer, stereo, frames, channels, mg * headroom, cg * headroom);
        }

        // Each bus through its own limiter: nothing reaches the device (or the recording) above the ceiling.
        _masterLimiter?.Process(buffer, channels, 0);
        if (hasCue) _cueLimiter?.Process(buffer, channels, 2);

        // The finished buffer, master on ch1-2, goes to the tap once (the mix recording copies ch1-2 only).
        _masterTap.Write(buffer, channels);
        FinishTiming(started, frames);
    }

    /// <summary>The largest absolute sample. Audio thread; no allocation.</summary>
    private float MaxAbs(ReadOnlySpan<float> samples)
    {
        int width = Vector<float>.Count;
        var widest = Vector<float>.Zero;
        int i = 0;
        for (; i <= samples.Length - width; i += width)
            widest = Vector.Max(widest, Vector.Abs(new Vector<float>(samples[i..])));
        float peak = 0f;
        for (int lane = 0; lane < width; lane++) peak = MathF.Max(peak, widest[lane]);
        for (; i < samples.Length; i++) peak = MathF.Max(peak, MathF.Abs(samples[i]));
        return peak;
    }


    /// <summary>Accumulate one deck's stereo into the interleaved device buffer:
    /// master (× <paramref name="masterGain"/>) on ch1-2, and — when the device
    /// has ≥4 channels — the pre-fader cue (× <paramref name="cueGain"/>) on
    /// ch3-4. Cue uses <paramref name="cueGain"/> only (never the fader), so a
    /// cued deck with its fader down is silent on master yet full on the cue.</summary>
    internal void MixDeckInto(
        Span<float> buffer, ReadOnlySpan<float> stereo, int frames, int channels,
        float masterGain, float cueGain)
    {
        // Vector paths for the two live layouts. Each lane does buffer + x * g
        // (plain multiply then add, never fused), exactly as the scalar loop
        // below, so the output is bit-identical to it.
        if (channels == 2)
        {
            // Master only: the device buffer has the deck's stereo layout, so
            // it is one contiguous multiply-add with a scalar tail.
            int samples = frames * 2;
            var src = stereo[..samples];
            var dst = buffer[..samples];
            var vmg = new Vector<float>(masterGain);
            int width = Vector<float>.Count;
            int vectorEnd = samples - samples % width;
            int i = 0;
            for (; i < vectorEnd; i += width)
                (new Vector<float>(dst[i..]) + new Vector<float>(src[i..]) * vmg).CopyTo(dst[i..]);
            for (; i < samples; i++)
                dst[i] += src[i] * masterGain;
            return;
        }
        if (channels == 4)
        {
            // Controller: one frame is [mL, mR, cL, cR] = [l, r, l, r] × [mg, mg, cg, cg].
            var gains = Vector128.Create(masterGain, masterGain, cueGain, cueGain);
            var src = stereo[..(frames * 2)];
            var dst = buffer[..(frames * 4)];
            for (int f = 0; f < frames; f++)
            {
                float l = src[f * 2];
                float r = src[f * 2 + 1];
                var frame = dst.Slice(f * 4, 4);
                (Vector128.Create(frame) + Vector128.Create(l, r, l, r) * gains).CopyTo(frame);
            }
            return;
        }

        bool hasCue = channels >= 4;
        for (int f = 0; f < frames; f++)
        {
            float l = stereo[f * 2];
            float r = stereo[f * 2 + 1];
            int o = f * channels;
            buffer[o]     += l * masterGain; // master L (ch1)
            buffer[o + 1] += r * masterGain; // master R (ch2)
            if (hasCue)
            {
                buffer[o + 2] += l * cueGain; // cue L (ch3) → headphones
                buffer[o + 3] += r * cueGain; // cue R (ch4) → headphones
            }
        }
    }
}
