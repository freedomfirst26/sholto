using Sholto.App.Audio.BeatFx;
using Sholto.TestSupport.Allocation;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests.BeatFx;

public sealed class FlangerEffectTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private readonly BeatFxSignals _s = new();

    private FlangerEffect NewFlanger() =>
        new(null!, _s.Format, new EffectOutputStage(_s.Format), new BeatFxRackOptions());

    /// <summary>RBJ band-pass (constant 0 dB peak) over a mono signal.</summary>
    private float[] BandPass(float[] x, double hz, double q)
    {
        double w = 2 * Math.PI * hz / BeatFxSignals.Rate, alpha = Math.Sin(w) / (2 * q), a0 = 1 + alpha;
        double b0 = alpha / a0, b2 = -alpha / a0, a1 = -2 * Math.Cos(w) / a0, a2 = (1 - alpha) / a0;
        var y = new float[x.Length];
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double v = b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x[i]; y2 = y1; y1 = v;
            y[i] = (float)v;
        }
        return y;
    }

    [Fact]
    public void The_notch_sweep_repeats_every_beats_at_the_tempo()
    {
        var flanger = NewFlanger();
        flanger.SetTempo(120);
        flanger.SetParam(FlangerEffect.BeatsParamId, 1);
        flanger.SetParam(FlangerEffect.EnabledParamId, 1);
        double period = 60.0 / 120;
        Assert.Equal(period, flanger.PeriodSeconds, 9);

        var band = BandPass(_s.Left(_s.Run([flanger], _s.Noise(4.5, seed: 5))), 1000, 4);
        int window = _s.Frames(0.01), hop = _s.Frames(0.002);
        var env = new List<double>();
        for (int t = _s.Frames(0.5); t + window < band.Length; t += hop) env.Add(_s.Rms(band, t, window));
        double mean = env.Average();
        var e = env.Select(v => v - mean).ToArray();

        int periodHops = (int)Math.Round(period * BeatFxSignals.Rate / hop);
        int best = 0;
        double bestCorr = double.MinValue;
        for (int lag = (int)(periodHops * 0.6); lag <= (int)(periodHops * 1.4); lag++)
        {
            double c = 0;
            for (int i = 0; i + lag < e.Length; i++) c += e[i] * e[i + lag];
            c /= e.Length - lag;
            if (c > bestCorr) { bestCorr = c; best = lag; }
        }
        double measured = best * hop / (double)BeatFxSignals.Rate;
        _output.WriteLine($"notch period {measured:F4} s (expected {period} s)");
        Assert.InRange(measured, period * 0.95, period * 1.05);
    }

    [Fact]
    public void Off_returns_exactly_the_input_after_10_ms()
    {
        var flanger = NewFlanger();
        flanger.SetParam(FlangerEffect.EnabledParamId, 1);
        var noise = _s.Noise(0.2, seed: 9);
        Assert.True(_s.MaxDiff(_s.Run([flanger], noise), noise) > 0.01f, "the flanger should change the sound while on");

        flanger.SetParam(FlangerEffect.EnabledParamId, 0);
        _s.Run([flanger], _s.Noise(0.01, seed: 10), block: 64);
        var after = _s.Noise(0.3, seed: 12);
        Assert.Equal(after, _s.Run([flanger], after));
    }

    [Fact]
    public void ProcessBuffer_allocates_nothing()
    {
        var flanger = NewFlanger();
        flanger.SetParam(FlangerEffect.EnabledParamId, 1);
        var buffer = _s.Sine(513.0 / BeatFxSignals.Rate, 440);
        flanger.Process(buffer, 2);
        var result = new AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 3; i++) flanger.Process(buffer, 2);
        });
        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
