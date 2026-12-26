using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;
using Sholto.TestSupport.Allocation;
using SoundFlow.Interfaces;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests;

/// <summary>Key lock in both in-memory providers: the pitch stays put off unity, the playhead still advances by
/// exactly the speed, unity stays bit-exact, mode switches and seeks declick, outside the stretch range the deck
/// plays as vinyl, and the end of the track still ends the stream. Every test runs against the whole-track
/// provider and the stem mix (track in the drums stem, other stems silent), built as
/// <see cref="VarispeedReaderTests"/> builds them. 48 kHz, 960-frame reads.</summary>
public class KeyLockProviderTests
{
    private const int Rate = 48000;
    private const int BufferFrames = 960;
    private const int SkipFrames = Rate / 2;   // pitch is measured after the first 0.5 s

    public static TheoryData<string> Providers => new() { "scratch", "stems" };

    public static TheoryData<string, float> ProvidersAndSpeeds => new()
    {
        { "scratch", 1.08f }, { "scratch", 0.92f }, { "stems", 1.08f }, { "stems", 0.92f },
    };

    private readonly PitchMeter _meter = new();
    private readonly TestSignals _signals = new();

    private static ISoundDataProvider Make(string kind, float[] interleaved, bool keyLock)
    {
        var varispeed = Options.Create(new VarispeedOptions());
        var keyLockOptions = Options.Create(new KeyLockOptions());
        var stretcher = new KeyLockStretcherFactory(keyLockOptions).Create();
        ISoundDataProvider provider;
        if (kind == "scratch")
        {
            provider = new ScratchDataProvider(interleaved, Rate, varispeed, stretcher, keyLockOptions);
        }
        else
        {
            var silent = new float[interleaved.Length];
            provider = new StemMixDataProvider(new StemSamples(interleaved, silent, silent, silent), Rate,
                Options.Create(new LoopOptions()), varispeed, stretcher, keyLockOptions);
        }
        ((IVarispeedProvider)provider).SetKeyLock(keyLock);
        return provider;
    }

    private static IVarispeedProvider Vp(ISoundDataProvider provider) => (IVarispeedProvider)provider;

    /// <summary>Reads <paramref name="buffers"/> full buffers and returns the left channel.</summary>
    private static float[] ReadLeft(ISoundDataProvider provider, int buffers)
    {
        var left = new float[buffers * BufferFrames];
        var buffer = new float[BufferFrames * 2];
        for (int b = 0; b < buffers; b++)
        {
            Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
            for (int i = 0; i < BufferFrames; i++) left[b * BufferFrames + i] = buffer[2 * i];
        }
        return left;
    }

    private static float MaxStep(ReadOnlySpan<float> signal)
    {
        float max = 0;
        for (int i = 1; i < signal.Length; i++) max = Math.Max(max, Math.Abs(signal[i] - signal[i - 1]));
        return max;
    }

    private double MeasureHz(string kind, float speed, bool keyLock)
    {
        var provider = Make(kind, _signals.SineFrames(4 * Rate, 1000), keyLock);
        Vp(provider).SetSpeed(speed);
        var left = ReadLeft(provider, 2 * Rate / BufferFrames);
        return _meter.DominantHz(left.AsSpan(SkipFrames), Rate, 800, 1300);
    }

    [Theory]
    [MemberData(nameof(ProvidersAndSpeeds))]
    public void Pitch_stays_put_at_8_percent(string kind, float speed)
    {
        double hz = MeasureHz(kind, speed, keyLock: true);
        Assert.True(Math.Abs(hz - 1000) <= 2, $"{kind} at {speed}x: {hz:F2} Hz");
    }

    [Theory]
    [MemberData(nameof(ProvidersAndSpeeds))]
    public void Pitch_moves_with_key_lock_off(string kind, float speed)
    {
        double hz = MeasureHz(kind, speed, keyLock: false);
        Assert.True(Math.Abs(hz - 1000 * speed) <= 2, $"{kind} at {speed}x: {hz:F2} Hz");
    }

    public static TheoryData<string, int, float> Shifts => new()
    {
        { "scratch", 2, 1f }, { "scratch", -3, 1f }, { "scratch", 6, 1.05f }, { "scratch", -6, 0.95f },
        { "stems", 2, 1f }, { "stems", -3, 1f }, { "stems", 6, 1.05f }, { "stems", -6, 0.95f },
    };

    [Theory]
    [MemberData(nameof(Shifts))]
    public void A_key_shift_moves_the_pitch_and_not_the_tempo(string kind, int semitones, float speed)
    {
        var provider = Make(kind, _signals.SineFrames(4 * Rate, 1000), keyLock: true);
        Vp(provider).SetSpeed(speed);
        Vp(provider).SetKeyShift(semitones);
        int buffers = 2 * Rate / BufferFrames;
        var left = ReadLeft(provider, buffers);

        double wanted = 1000 * Math.Pow(2, semitones / 12.0);
        double hz = _meter.DominantHz(left.AsSpan(SkipFrames), Rate, 600, 1600);
        Assert.True(Math.Abs(hz - wanted) <= 4, $"{kind} {semitones:+0;-0} at {speed}x: {hz:F2} Hz, wanted {wanted:F2}");

        double frames = buffers * BufferFrames * (double)speed;
        Assert.InRange(provider.Position / 2.0, frames - 2, frames + 2);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Taking_a_key_shift_away_is_bit_exact_again_and_never_clicks(string kind)
    {
        var track = _signals.SineFrames(4 * Rate, 1000);
        var provider = Make(kind, track, keyLock: true);
        float natural = MaxStep(ReadLeft(provider, 10));
        Vp(provider).SetKeyShift(4);
        var shifted = ReadLeft(provider, 20);
        Vp(provider).SetKeyShift(0);
        var back = ReadLeft(provider, 20);

        // A sine a third higher steps 1.26 times further; a click would step many times that.
        Assert.True(MaxStep(shifted) < 2 * natural, $"{kind}: {MaxStep(shifted)} against {natural}");
        Assert.True(MaxStep(back) < 2 * natural, $"{kind}: {MaxStep(back)} against {natural}");
        int end = provider.Position / 2;
        for (int i = 0; i < BufferFrames; i++)
            Assert.Equal(track[2 * (end - BufferFrames + i)], back[^(BufferFrames - i)]);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void A_shifted_deck_with_key_lock_off_plays_as_vinyl(string kind)
    {
        // What a scratch does: the deck turns the provider's Key lock off for as long as the hand is on the record.
        var provider = Make(kind, _signals.SineFrames(4 * Rate, 1000), keyLock: false);
        Vp(provider).SetKeyShift(5);
        var left = ReadLeft(provider, 2 * Rate / BufferFrames);

        Assert.InRange(_meter.DominantHz(left.AsSpan(SkipFrames), Rate, 600, 1600), 998, 1002);
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Ramping_speed_while_stretched_keeps_position_exact(string kind)
    {
        var provider = Make(kind, _signals.SineFrames(4 * Rate, 1000), keyLock: true);
        var buffer = new float[BufferFrames * 2];
        double expected = 0;
        float last = float.NaN;
        for (int b = 0; b < 100; b++)
        {
            float speed = b % 2 == 0 ? 1.03f : 1.05f;
            Vp(provider).SetSpeed(speed);
            Assert.Equal(buffer.Length, provider.ReadBytes(buffer));

            // The providers' per-frame ramp from the speed the last buffer ended on.
            float start = float.IsNaN(last) ? speed : last;
            for (int i = 0; i < BufferFrames; i++)
                expected += start + (speed - start) * ((i + 1) / (float)BufferFrames);
            last = speed;
        }
        Assert.True(Math.Abs(provider.Position / 2.0 - expected) <= 1,
            $"{kind}: position {provider.Position / 2.0} frames, expected {expected}");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Unity_with_key_lock_on_is_bit_exact(string kind)
    {
        var source = _signals.NoiseFrames(Rate, 1234, 0.5f);
        var provider = Make(kind, source, keyLock: true);
        Vp(provider).SetSpeed(1f);
        var buffer = new float[BufferFrames * 2];
        for (int b = 0; b < 10; b++)
        {
            Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
            Assert.True(buffer.AsSpan().SequenceEqual(source.AsSpan(b * buffer.Length, buffer.Length)), $"buffer {b}");
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Scratch_provider_unity_after_an_excursion_is_bit_exact(string kind)
    {
        var source = _signals.NoiseFrames(Rate, 1234, 0.5f);
        var provider = Make(kind, source, keyLock: false);
        var buffer = new float[BufferFrames * 2];

        Vp(provider).SetSpeed(1.02f);
        provider.ReadBytes(buffer);
        Vp(provider).SetSpeed(1f);
        provider.ReadBytes(buffer);   // ramps from 1.02 back to 1.0, leaving a fractional position

        int frame = provider.Position / 2;
        for (int b = 0; b < 5; b++)
        {
            Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
            var expected = source.AsSpan((frame + b * BufferFrames) * 2, buffer.Length);
            Assert.True(buffer.AsSpan().SequenceEqual(expected), $"{kind}: buffer {b} after the excursion");
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Toggling_key_lock_does_not_click(string kind)
    {
        var provider = Make(kind, _signals.SineFrames(4 * Rate, 100), keyLock: true);
        Vp(provider).SetSpeed(1.05f);
        var left = new List<float>();
        for (int b = 0; b < 40; b++)
        {
            if (b % 4 == 0) Vp(provider).SetKeyLock(b % 8 == 0);
            left.AddRange(ReadLeft(provider, 1));
        }
        float step = MaxStep(left.ToArray());
        Assert.True(step <= 0.05f, $"{kind}: largest step {step}");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Outside_the_key_lock_range_plays_vinyl(string kind)
    {
        foreach (float speed in new[] { -1.0f, 0.3f, 3.0f })
        {
            var source = _signals.SineFrames(4 * Rate, 1000);
            var on = Make(kind, source, keyLock: true);
            var off = Make(kind, source, keyLock: false);
            on.Seek(2 * Rate * 2);
            off.Seek(2 * Rate * 2);
            Vp(on).SetSpeed(speed);
            Vp(off).SetSpeed(speed);
            Assert.True(ReadLeft(on, 20).AsSpan().SequenceEqual(ReadLeft(off, 20)), $"{kind} at {speed}x");
        }

        // Crossing the top of the range (vinyl above it, stretched below) declicks like any mode switch.
        var crossing = Make(kind, _signals.SineFrames(10 * Rate, 100), keyLock: true);
        var signal = new List<float>();
        for (int b = 0; b < 24; b++)
        {
            Vp(crossing).SetSpeed(b / 4 % 2 == 0 ? 1.9f : 2.1f);
            signal.AddRange(ReadLeft(crossing, 1));
        }
        float step = MaxStep(signal.ToArray());
        Assert.True(step <= 0.05f, $"{kind}: largest step crossing 2.0x {step}");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Seek_while_stretched_plays_from_the_target(string kind)
    {
        const int frames = 200_000;
        var ramp = new float[frames * 2];
        for (int f = 0; f < frames; f++) ramp[2 * f] = ramp[2 * f + 1] = (float)f / frames;
        var provider = Make(kind, ramp, keyLock: true);
        Vp(provider).SetSpeed(1.05f);
        ReadLeft(provider, 10);

        provider.Seek(96_000 * 2);
        var left = ReadLeft(provider, 1);
        for (int i = 256; i < BufferFrames; i++)
        {
            double expected = (96_000 + i * 1.05) / frames;
            Assert.True(Math.Abs(left[i] - expected) <= 0.01, $"{kind}: frame {i} after the seek read {left[i]}, expected {expected}");
        }
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void End_of_track_while_stretched_ends_the_stream(string kind)
    {
        var provider = Make(kind, _signals.SineFrames(10_000, 1000), keyLock: true);
        bool ended = false;
        provider.EndOfStreamReached += (_, _) => ended = true;
        provider.Seek((10_000 - 100) * 2);
        Vp(provider).SetSpeed(1.05f);
        var buffer = new float[BufferFrames * 2];

        int first = provider.ReadBytes(buffer);
        Assert.InRange(first, 2, buffer.Length - 2);
        Assert.False(ended);

        Assert.Equal(0, provider.ReadBytes(buffer));
        Assert.True(ended);
    }

    [Fact]
    public void Stem_gains_apply_while_stretched()
    {
        var drums = _signals.SineFrames(4 * Rate, 1000);
        var vocals = _signals.SineFrames(4 * Rate, 1500);
        var silent = new float[drums.Length];
        var keyLockOptions = Options.Create(new KeyLockOptions());
        var provider = new StemMixDataProvider(new StemSamples(drums, vocals, silent, silent), Rate,
            Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()),
            new KeyLockStretcherFactory(keyLockOptions).Create(), keyLockOptions);
        provider.SetKeyLock(true);
        provider.SetGain(StemMixDataProvider.Vocals, 0f);
        provider.SetSpeed(1.08f);

        var left = ReadLeft(provider, 2 * Rate / BufferFrames).AsSpan(SkipFrames);
        double at1000 = Math.Sqrt(_meter.Power(left, Rate, 1000));
        double at1500 = Math.Sqrt(_meter.Power(left, Rate, 1500));
        Assert.True(at1500 < 0.01 * at1000, $"1500 Hz at {at1500 / at1000:P3} of 1000 Hz");
    }

    [Fact]
    public void Loop_wrap_while_stretched_is_continuous()
    {
        const long loopStartFrame = Rate;
        const long loopFrames = 12_345;
        var provider = (StemMixDataProvider)Make("stems", _signals.SineFrames(4 * Rate, 100), keyLock: true);
        var loop = new LoopRegion(loopStartFrame * 2, (loopStartFrame + loopFrames) * 2);
        provider.BuildLoopTail(loop.EndSample);
        provider.SetLoop(loop);
        provider.Seek((int)loop.StartSample);
        provider.SetSpeed(1.05f);

        var signal = new List<float>();
        int buffers = (int)Math.Ceiling(5.5 * loopFrames / 1.05 / BufferFrames);
        for (int b = 0; b < buffers; b++)
        {
            signal.AddRange(ReadLeft(provider, 1));
            Assert.InRange(provider.Position, loop.StartSample, loop.EndSample - 1);
        }
        float step = MaxStep(signal.ToArray());
        Assert.True(step <= 0.05f, $"largest step across 5 wraps {step}");
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void Key_locked_read_allocates_nothing(string kind)
    {
        var provider = Make(kind, _signals.SineFrames(20 * Rate, 1000), keyLock: true);
        Vp(provider).SetSpeed(1.08f);
        var buffer = new float[BufferFrames * 2];
        provider.ReadBytes(buffer); // warm up (JIT)

        var result = new AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 10; i++) provider.ReadBytes(buffer);
        });

        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }

    [Trait("Category", "Timing")]
    [Fact]
    public void Four_stems_stretched_cost_under_5_percent()
    {
        var keyLockOptions = Options.Create(new KeyLockOptions());
        var provider = new StemMixDataProvider(
            new StemSamples(_signals.SineFrames(12 * Rate, 100), _signals.SineFrames(12 * Rate, 1000), _signals.SineFrames(12 * Rate, 300), _signals.NoiseFrames(12 * Rate, 1234, 0.2f)),
            Rate, Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()),
            new KeyLockStretcherFactory(keyLockOptions).Create(), keyLockOptions);
        provider.SetKeyLock(true);
        provider.SetSpeed(1.08f);
        var buffer = new float[BufferFrames * 2];
        provider.ReadBytes(buffer); // warm up (JIT)

        var clock = Stopwatch.StartNew();
        for (int b = 0; b < 10 * Rate / BufferFrames; b++) provider.ReadBytes(buffer);
        clock.Stop();

        Assert.True(clock.ElapsedMilliseconds < 500, $"10 s of four stems at 1.08x took {clock.ElapsedMilliseconds} ms");
    }
}
