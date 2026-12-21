using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Allocation;
using SoundFlow.Interfaces;
using Xunit.Abstractions;

namespace Sholto.App.Audio.Tests;

/// <summary>
/// Proof for the windowed-sinc varispeed read (audit recommendation 4): a pitched deck keeps its top end and adds
/// no audible distortion, at the speeds a DJ actually plays (-6 %, the FLX4 fader's first step off centre at
/// +-6 % range, +6 %), and it costs a small slice of the audio callback. Each tone test also measures the old
/// two-point linear interpolation at the same read positions and prints both, so the before/after is in the
/// test log.
/// </summary>
public class SincVarispeedQualityTests(ITestOutputHelper output)
{
    private const int Rate = 48000;
    private const int BufferFrames = 128;   // 2.67 ms at 48 kHz: the live callback
    private const int SettleFrames = 1024;  // past the kernel's reach before the track start
    private const int MeasureFrames = 16384;

    private readonly ITestOutputHelper _output = output;

    public static TheoryData<string, float, double> Tones()
    {
        var data = new TheoryData<string, float, double>();
        foreach (var kind in new[] { "scratch", "stems" })
            foreach (var speed in new[] { 0.94f, 1.00047f, 1.06f })
                foreach (var hz in new[] { 10000.0, 12500.0, 15000.0 })
                    data.Add(kind, speed, hz);
        return data;
    }

    [Theory]
    [MemberData(nameof(Tones))]
    public void A_pitched_tone_loses_under_half_a_dB_and_keeps_SINAD_above_80_dB(string kind, float speed, double hz)
    {
        var source = Sine((int)((SettleFrames + MeasureFrames) * 1.1) + 4096, hz, 0.5);
        var provider = Make(kind, source);
        ((IVarispeedProvider)provider).SetSpeed(speed);
        var played = new float[SettleFrames + MeasureFrames];
        var buffer = new float[BufferFrames * 2];
        for (int at = 0; at < played.Length; at += BufferFrames)
        {
            Assert.Equal(buffer.Length, provider.ReadBytes(buffer));
            for (int f = 0; f < BufferFrames; f++) played[at + f] = buffer[f * 2];
        }

        // The same positions read the old way: two-point linear interpolation.
        var linear = new float[played.Length];
        double srcFrame = 0;
        for (int f = 0; f < linear.Length; f++, srcFrame += speed)
        {
            int i = (int)Math.Floor(srcFrame);
            float frac = (float)(srcFrame - i);
            linear[f] = source[i * 2] + frac * (source[i * 2 + 2] - source[i * 2]);
        }

        double omega = 2 * Math.PI * hz * speed / Rate;
        var (sincLoss, sincSinad) = Fit(played, omega, 0.5);
        var (linearLoss, linearSinad) = Fit(linear, omega, 0.5);
        _output.WriteLine($"{kind} {speed}x {hz / 1000:0.0} kHz: sinc loss {sincLoss:0.000} dB, SINAD {sincSinad:0.0} dB"
                          + $" | linear loss {linearLoss:0.000} dB, SINAD {linearSinad:0.0} dB");

        Assert.True(sincLoss < 0.5, $"level loss {sincLoss:0.000} dB");
        Assert.True(sincSinad > 80, $"SINAD {sincSinad:0.0} dB");
    }

    [Theory]
    [InlineData("scratch", 1.06f)]
    [InlineData("stems", 1.06f)]
    [InlineData("stems", 0.94f)]
    [InlineData("stems", -2.5f)]
    [InlineData("stems", 8f)]
    [Trait("Category", "Timing")]
    public void A_callback_costs_under_5_percent_of_its_budget(string kind, float speed)
    {
        var provider = Make(kind, Noise(30 * Rate));
        if (speed < 0) provider.Seek(29 * Rate * 2);
        ((IVarispeedProvider)provider).SetSpeed(speed);
        var buffer = new float[BufferFrames * 2];
        for (int i = 0; i < 200; i++) provider.ReadBytes(buffer); // warm up (JIT, tiering)

        // Best of five runs of 400 callbacks (~1 s of audio), so a busy test machine reads as noise, not cost.
        const int callbacks = 400;
        double perCallbackUs = double.MaxValue;
        for (int run = 0; run < 5; run++)
        {
            if (speed < 0) provider.Seek(29 * Rate * 2);
            else provider.Seek(0);
            provider.ReadBytes(buffer);
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < callbacks; i++) provider.ReadBytes(buffer);
            clock.Stop();
            perCallbackUs = Math.Min(perCallbackUs, clock.Elapsed.TotalMicroseconds / callbacks);
        }

        // The budget is for the shipped, optimised build; an unoptimised (Debug) test build runs the same code
        // several times slower, so it is held to four times the share.
        bool optimised = typeof(ScratchDataProvider).Assembly.GetCustomAttribute<DebuggableAttribute>()
            ?.IsJITOptimizerDisabled != true;
        double share = optimised ? 0.05 : 0.20;
        double budgetUs = BufferFrames * 1e6 / Rate;
        _output.WriteLine($"{kind} {speed}x: {perCallbackUs:0.00} us per {BufferFrames}-frame callback"
                          + $" = {100 * perCallbackUs / budgetUs:0.00} % of {budgetUs:0} us"
                          + (optimised ? "" : " (unoptimised build)"));
        Assert.True(perCallbackUs < share * budgetUs, $"{perCallbackUs:0.0} us per callback");
    }

    [Theory]
    [InlineData("scratch", 1.06f)]
    [InlineData("stems", 0.94f)]
    [InlineData("stems", -3f)]
    public void The_sinc_read_allocates_nothing(string kind, float speed)
    {
        var provider = Make(kind, Noise(10 * Rate));
        if (speed < 0) provider.Seek(9 * Rate * 2);
        ((IVarispeedProvider)provider).SetSpeed(speed);
        var buffer = new float[BufferFrames * 2];
        provider.ReadBytes(buffer); // warm up (JIT)

        var result = new AllocationWindows(5).Measure(() =>
        {
            for (int i = 0; i < 10; i++) provider.ReadBytes(buffer);
        });

        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }

    /// <summary>Least-squares fit of a sine at <paramref name="omega"/> (plus DC) to the measured stretch:
    /// returns the level lost against <paramref name="amplitude"/> in dB, and the fitted sine's power over the
    /// residual's (SINAD) in dB.</summary>
    private static (double LossDb, double SinadDb) Fit(float[] y, double omega, double amplitude)
    {
        double ss = 0, sc = 0, s1 = 0, cc = 0, c1 = 0, n = 0, ys = 0, yc = 0, y1 = 0;
        for (int i = SettleFrames; i < y.Length; i++)
        {
            double s = Math.Sin(omega * i), c = Math.Cos(omega * i);
            ss += s * s; sc += s * c; s1 += s; cc += c * c; c1 += c; n += 1;
            ys += y[i] * s; yc += y[i] * c; y1 += y[i];
        }
        var (a, b, d) = Solve(ss, sc, s1, sc, cc, c1, s1, c1, n, ys, yc, y1);
        double signal = 0, residual = 0;
        for (int i = SettleFrames; i < y.Length; i++)
        {
            double fit = a * Math.Sin(omega * i) + b * Math.Cos(omega * i);
            double r = y[i] - fit - d;
            signal += fit * fit;
            residual += r * r;
        }
        double level = Math.Sqrt(a * a + b * b);
        return (20 * Math.Log10(amplitude / level), 10 * Math.Log10(signal / residual));
    }

    /// <summary>Cramer's rule for a 3x3 system.</summary>
    private static (double, double, double) Solve(double a11, double a12, double a13, double a21, double a22,
        double a23, double a31, double a32, double a33, double b1, double b2, double b3)
    {
        double det = a11 * (a22 * a33 - a23 * a32) - a12 * (a21 * a33 - a23 * a31) + a13 * (a21 * a32 - a22 * a31);
        double x = (b1 * (a22 * a33 - a23 * a32) - a12 * (b2 * a33 - a23 * b3) + a13 * (b2 * a32 - a22 * b3)) / det;
        double y = (a11 * (b2 * a33 - a23 * b3) - b1 * (a21 * a33 - a23 * a31) + a13 * (a21 * b3 - b2 * a31)) / det;
        double z = (a11 * (a22 * b3 - b2 * a32) - a12 * (a21 * b3 - b2 * a31) + b1 * (a21 * a32 - a22 * a31)) / det;
        return (x, y, z);
    }

    /// <summary>The whole-track provider, or the stem mix with the track split across all four stems at
    /// mixed gains (so the gain-weighted sum is the track again).</summary>
    private static ISoundDataProvider Make(string kind, float[] interleaved)
    {
        if (kind == "scratch") return new ScratchDataProvider(interleaved, Rate);
        var quarter = new float[interleaved.Length];
        for (int i = 0; i < quarter.Length; i++) quarter[i] = interleaved[i] * 0.25f;
        var provider = new StemMixDataProvider(new StemSamples(quarter, quarter, quarter, quarter), Rate,
            Options.Create(new LoopOptions()));
        return provider;
    }

    private static float[] Sine(int frames, double hz, double amplitude)
    {
        var data = new float[frames * 2];
        for (int f = 0; f < frames; f++)
        {
            float v = (float)(amplitude * Math.Sin(2 * Math.PI * hz * f / Rate));
            data[f * 2] = v;
            data[f * 2 + 1] = v;
        }
        return data;
    }

    private static float[] Noise(int frames)
    {
        var random = new Random(4);
        var data = new float[frames * 2];
        for (int i = 0; i < data.Length; i++) data[i] = (float)(random.NextDouble() - 0.5);
        return data;
    }
}
