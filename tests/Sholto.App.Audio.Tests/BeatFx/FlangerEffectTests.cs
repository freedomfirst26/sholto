using Sholto.App.Audio.BeatFx;
using Sholto.App.Audio.Effects;
using Sholto.TestSupport.Allocation;
using Sholto.App.Audio.Tests.Signals;

namespace Sholto.App.Audio.Tests.BeatFx;

public sealed class FlangerEffectTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;
    private readonly TestSignals _s = new();

    private FlangerEffect NewFlanger() =>
        new(null!, _s.Format, new EffectOutputStage(_s.Format), new BeatFxRackOptions());

    /// <summary>RBJ band-pass (constant 0 dB peak) over a mono signal.</summary>
    private float[] BandPass(float[] x, double hz, double q)
    {
        double w = 2 * Math.PI * hz / TestSignals.Rate, alpha = Math.Sin(w) / (2 * q), a0 = 1 + alpha;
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

        int periodHops = (int)Math.Round(period * TestSignals.Rate / hop);
        int best = 0;
        double bestCorr = double.MinValue;
        for (int lag = (int)(periodHops * 0.6); lag <= (int)(periodHops * 1.4); lag++)
        {
            double c = 0;
            for (int i = 0; i + lag < e.Length; i++) c += e[i] * e[i + lag];
            c /= e.Length - lag;
            if (c > bestCorr) { bestCorr = c; best = lag; }
        }
        double measured = best * hop / (double)TestSignals.Rate;
        _output.WriteLine($"notch period {measured:F4} s (expected {period} s)");
        Assert.InRange(measured, period * 0.95, period * 1.05);
    }

    /// <summary>
    /// At 130 BPM and 16 beats the read position reaches about -0.0000038 at frame 1,093,921 (22.8 s after switching on).
    /// In float, adding the line length to that gives the length itself, one past the end.
    /// </summary>
    [Fact]
    public void A_read_position_a_hair_below_zero_wraps_to_the_start_of_the_line()
    {
        var flanger = NewFlanger();
        flanger.SetTempo(130);
        flanger.SetParam(FlangerEffect.BeatsParamId, 16);
        flanger.SetParam(FlangerEffect.EnabledParamId, 1);

        var wet = _s.Run([flanger], _s.Noise(25, seed: 7), block: 512);

        Assert.All(wet, v => Assert.True(float.IsFinite(v)));
    }
}
