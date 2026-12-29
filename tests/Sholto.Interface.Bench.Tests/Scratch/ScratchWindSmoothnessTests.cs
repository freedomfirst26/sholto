using Sholto.App.Analysis.Analyzers;
using Sholto.App.Audio.Decoding;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Scratch;

namespace Sholto.Interface.Bench.Tests.Scratch;

/// <summary>A steady hand on the top platter plays a steady speed, backwards exactly as forwards: wound through the real
/// FLX4 controller path on a headless core and rendered through the engine, with jog messages, 60 Hz frames and
/// audio callbacks interleaved as they are live (bug 2026-12-20: a backward wind "catching"). The flutter limits sit
/// well under what the per-frame tick count produced (4.3 % at 1x, 10 % at 0.1x, 7.3 % with 8 ms messages).</summary>
public class ScratchWindSmoothnessTests
{
    private IScratchProbe? _made;
    private IScratchProbe _probe => _made ??= CreateProbe();

    private IScratchProbe CreateProbe()
    {
        new NativeLibraryGate().SkipWithoutIt();
        return new NativeScratchProbeFactory(new AudioFileDecoder([]),
            new AnalysisProvider((_, _) => throw new NotSupportedException("not used")),
            new ImmediateAppThread(), new RecordingLogFactory()).Create();
    }

    public static TheoryData<double, bool, bool, bool> SteadyWinds => new()
    {
        // rate, stems, key lock, deck playing
        { -1.0, false, false, true },
        { 1.0, false, false, true },
        { -1.0, true, false, true },
        { -1.0, false, true, true },
        { -1.0, true, true, false },
        { -3.0, false, false, true },
        { 3.0, true, false, true },
        { -0.3, false, false, false },
    };

    [Theory]
    [MemberData(nameof(SteadyWinds))]
    public void A_steady_wind_plays_a_steady_speed(double rate, bool stems, bool keyLock, bool playing)
    {
        var r = _probe.Run(new ScratchProbeCase($"wind {rate}", rate, Stems: stems, KeyLock: keyLock, Playing: playing,
            TempoPosition: keyLock ? 0.6 : 0.5));

        Assert.InRange(r.MeanRate / rate, 0.99, 1.03);
        Assert.True(r.RateJitter < 0.02, r.ToString());
        Assert.Equal(0, r.WrongWayMs);
        Assert.Equal(0, r.StallMs);
        Assert.True(r.MaxStepFrames < Math.Abs(rate) * 1.1 + 0.1, r.ToString());
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.3)]
    [InlineData(0.1)]
    public void Backwards_is_as_smooth_as_forwards(double speed)
    {
        var forward = _probe.Run(new ScratchProbeCase("forward", speed));
        var backward = _probe.Run(new ScratchProbeCase("backward", -speed));

        Assert.Equal(forward.RateJitter, backward.RateJitter, 3);
        Assert.Equal(forward.MeanRate, -backward.MeanRate, 2);
        Assert.Equal(0, backward.WrongWayMs);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(4.0)]
    [InlineData(8.0)]
    public void The_message_rate_does_not_beat_against_the_frame_rate(double messageIntervalMs)
    {
        var r = _probe.Run(new ScratchProbeCase("wind", -1.0, MessageIntervalMs: messageIntervalMs));

        Assert.True(r.RateJitter < 0.015, r.ToString());
    }

    [Fact]
    public void A_slow_wind_stays_steady()
    {
        var r = _probe.Run(new ScratchProbeCase("slow", -0.1));

        Assert.True(r.RateJitter < 0.04, r.ToString());
        Assert.Equal(0, r.StallMs);
    }

    [Fact]
    public void Late_message_delivery_neither_slows_nor_stalls_the_wind()
    {
        var r = _probe.Run(new ScratchProbeCase("jittered", -1.0, MessageIntervalMs: 1, JitterMs: 8));

        Assert.InRange(r.MeanRate, -1.01, -0.98);
        Assert.True(r.RateJitter < 0.04, r.ToString());
        Assert.Equal(0, r.StallMs);
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(-3.0)]
    public void A_hand_that_stops_stops_the_audio_as_quickly_as_before(double rate)
    {
        var r = _probe.Run(new ScratchProbeCase("stop", rate, HoldSeconds: 0.3));

        Assert.NotNull(r.StopMs);
        Assert.True(r.StopMs <= 90, r.ToString());
    }

    [Fact]
    public void A_flickering_touch_sensor_does_not_interrupt_the_wind()
    {
        var r = _probe.Run(new ScratchProbeCase("flicker", -1.0, FlickerEveryMs: 200, FlickerMs: 20));

        Assert.True(r.RateJitter < 0.02, r.ToString());
        Assert.Equal(0, r.WrongWayMs);
    }
}
