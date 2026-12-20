using Sholto.App.Audio.BeatFx;
using Sholto.TestSupport.Allocation;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests.BeatFx;

public sealed class FilterSweepEffectTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private readonly BeatFxSignals _s = new();

    private FilterSweepEffect NewFilter() =>
        new(null!, _s.Format, new EffectOutputStage(_s.Format), new BeatFxRackOptions());

    [Fact]
    public void A_5_khz_tone_is_cut_hardest_half_way_through_the_cycle()
    {
        var filter = NewFilter();
        filter.SetTempo(120);
        filter.SetParam(FilterSweepEffect.BeatsParamId, 1);
        filter.SetParam(FilterSweepEffect.EnabledParamId, 1);
        double period = 60.0 / 120;
        Assert.Equal(period, filter.PeriodSeconds, 9);

        var left = _s.Left(_s.Run([filter], _s.Sine(1.5, 5000)));
        int window = _s.Frames(0.02);
        int cycleStart = _s.Frames(period); // the second cycle, clear of the switch-on ramp
        var rms = new List<(double at, double db)>();
        for (int c = 0; c <= _s.Frames(period); c += _s.Frames(0.001))
        {
            int centre = cycleStart + c;
            rms.Add((c / (double)BeatFxSignals.Rate, 20 * Math.Log10(_s.Rms(left, centre - window / 2, window))));
        }
        var lowest = rms.MinBy(r => r.db);
        var highest = rms.MaxBy(r => r.db);
        _output.WriteLine($"lowest {lowest.db:F1} dB at {lowest.at:F3} s, highest {highest.db:F1} dB at {highest.at:F3} s");

        Assert.InRange(lowest.at, period * 0.45, period * 0.55);
        Assert.True(highest.db - lowest.db >= 20, $"sweep depth {highest.db - lowest.db:F1} dB");
        // The cycle's ends are the top of the sweep. Q 1.5 resonance peaks a little inside them (the cutoff passing
        // 5 kHz), so the ends are held to within 3 dB of the loudest point rather than being the loudest point.
        Assert.True(rms[0].db >= highest.db - 3, $"start {rms[0].db:F1} dB");
        Assert.True(rms[^1].db >= highest.db - 3, $"end {rms[^1].db:F1} dB");
    }

    [Fact]
    public void Off_returns_exactly_the_input_after_10_ms()
    {
        var filter = NewFilter();
        filter.SetParam(FilterSweepEffect.EnabledParamId, 1);
        var noise = _s.Noise(0.2, seed: 21);
        Assert.True(_s.MaxDiff(_s.Run([filter], noise), noise) > 0.01f, "the filter should change the sound while on");

        filter.SetParam(FilterSweepEffect.EnabledParamId, 0);
        _s.Run([filter], _s.Noise(0.01, seed: 22), block: 64);
        var after = _s.Noise(0.3, seed: 23);
        Assert.Equal(after, _s.Run([filter], after));
    }

    [Fact]
    public void ProcessBuffer_allocates_nothing()
    {
        var filter = NewFilter();
        filter.SetParam(FilterSweepEffect.EnabledParamId, 1);
        var buffer = _s.Sine(513.0 / BeatFxSignals.Rate, 440);
        filter.Process(buffer, 2);
        var result = new AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 3; i++) filter.Process(buffer, 2);
        });
        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
