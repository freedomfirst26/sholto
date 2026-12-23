using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Stems;
using Sholto.Data.Logging;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>The balancer's safety net: stems at the wrong level or late against the track are played as separated, never subtracted.</summary>
public class StemAgreementTests(ITestOutputHelper output)
{
    private const int Rate = 48000;
    private const int Frames = Rate * 12;
    private readonly ITestOutputHelper _output = output;
    private readonly RecordingLog _log = new("Stems");
    private readonly StemAgreementMeter _meter = new(Options.Create(new StemBalanceOptions()));

    /// <summary>drums, vocals, bass and other of a made-up track, interleaved: the drums carry a third of its power, as in dance music.</summary>
    private float[][] Parts()
    {
        var rng = new Random(21);
        var parts = Enumerable.Range(0, 4).Select(_ => new float[Frames * 2]).ToArray();
        for (int i = 0; i < Frames; i++)
        {
            double t = i / (double)Rate, hit = Math.Exp(-(t % 0.5) * 14);
            for (int c = 0; c < 2; c++)
            {
                parts[0][2 * i + c] = (float)(hit * (0.7 * Math.Sin(2 * Math.PI * 60 * t) + 0.8 * (rng.NextDouble() * 2 - 1)));
                parts[1][2 * i + c] = (float)(0.2 * Math.Sin(2 * Math.PI * 523 * t + 3 * Math.Sin(2 * Math.PI * 0.8 * t)));
                parts[2][2 * i + c] = (float)(0.3 * Math.Sin(2 * Math.PI * 48 * t));
                parts[3][2 * i + c] = (float)(0.15 * Math.Sin(2 * Math.PI * (c == 0 ? 330 : 392) * t) + 0.03 * (rng.NextDouble() * 2 - 1));
            }
        }
        return parts;
    }

    private float[] Sum(float[][] parts)
    {
        var sum = new float[parts[0].Length];
        foreach (var p in parts)
            for (int i = 0; i < sum.Length; i++) sum[i] += p[i];
        return sum;
    }

    private float[] Scaled(float[] a, float gain) => a.Select(x => x * gain).ToArray();

    private float[] Late(float[] a, int frames)
    {
        var late = new float[a.Length];
        if (frames >= 0) Array.Copy(a, 0, late, frames * 2, a.Length - frames * 2);
        else Array.Copy(a, -frames * 2, late, 0, a.Length + frames * 2);
        return late;
    }

    private void AssertRejected(StemSamples stems, float[] mixture)
    {
        _output.WriteLine($"{_meter.Measure(stems, mixture)}");
        var other = stems.Other.Span.ToArray();

        new StemMixtureBalancerBuilder().Build(_log).Balance(stems, mixture);

        Assert.True(stems.Other.Span.SequenceEqual(other), "Other was rebuilt from stems that do not match the track");
        var line = Assert.Single(_log.Lines);
        Assert.Equal(LogLevel.Warn, line.Level);
        Assert.Contains("stems do not match the track", line.Message);
    }

    [Theory]
    [InlineData(1203)]
    [InlineData(-1203)]
    [InlineData(20)]
    public void A_set_out_of_time_with_the_track_is_rejected(int lateBy)
    {
        var parts = Parts();
        var late = parts.Select(p => Late(p, lateBy)).ToArray();
        var stems = new StemSamples(late[0], late[1], late[2], late[3]);

        AssertRejected(stems, Sum(parts));

        Assert.Equal(lateBy, _meter.Measure(stems, Sum(parts))!.Value.LagFrames);
        Assert.Contains($"{lateBy} samples late", _log.Lines[0].Message);
    }

    [Theory]
    [InlineData(1.51f)]
    [InlineData(1.301f)]
    public void Drums_that_are_too_quiet_are_rejected(float divisor)
    {
        var parts = Parts();

        AssertRejected(new StemSamples(Scaled(parts[0], 1 / divisor), parts[1], parts[2], parts[3]), Sum(parts));
    }

    [Fact]
    public void Stems_of_another_track_are_rejected()
    {
        var parts = Parts();
        var rng = new Random(4);
        var otherTrack = Enumerable.Range(0, Frames * 2).Select(_ => (float)(rng.NextDouble() - 0.5)).ToArray();

        AssertRejected(new StemSamples(parts[0], parts[1], parts[2], parts[3]), otherTrack);
    }

    [Fact]
    public void Stems_with_only_the_models_own_error_are_balanced_and_sum_to_the_track_exactly()
    {
        var parts = Parts();
        var rng = new Random(8);
        // The model's error on real tracks: about -37 dB of noise, belonging to no stem.
        var mixture = Sum(parts).Select(x => x + (float)((rng.NextDouble() * 2 - 1) * 0.01)).ToArray();
        var stems = new StemSamples(parts[0], parts[1], parts[2], parts[3]);
        var agreement = _meter.Measure(stems, mixture)!.Value;
        _output.WriteLine($"{agreement}");

        new StemMixtureBalancerBuilder().Build(_log).Balance(stems, mixture);

        Assert.Empty(_log.Lines);
        Assert.InRange(agreement.LeftoverDb, -40, -34);
        Assert.True(agreement.LevelErrorDb < -60);
        float worst = 0;
        for (int i = 0; i < mixture.Length; i++)
            worst = Math.Max(worst, Math.Abs(mixture[i] - (stems.Drums.Span[i] + stems.Vocals.Span[i] + stems.Bass.Span[i] + stems.Other.Span[i])));
        Assert.True(worst < 1e-6f, $"largest difference {worst}");
    }

    [Fact]
    public void An_old_set_is_never_balanced_even_when_it_looks_right()
    {
        var parts = Parts();
        var other = parts[3].ToArray();
        var stems = new StemSamples(parts[0], parts[1], parts[2], parts[3]) { MatchTrack = false };

        new StemMixtureBalancerBuilder().Build(_log).Balance(stems, Sum(parts).Select(x => x * 1.001f).ToArray());

        Assert.Equal(other, stems.Other.Span.ToArray());
    }

    [Fact]
    public void Too_little_sound_to_compare_is_not_measured()
    {
        Assert.Null(_meter.Measure(new StemSamples(new float[200], new float[200], new float[200], new float[200]), new float[200]));
        float[] Silence() => new float[Frames * 2];
        Assert.Null(_meter.Measure(new StemSamples(Silence(), Silence(), Silence(), Silence()), Silence()));
    }

    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new StemBalanceOptions();
        Assert.Equal(-22, o.LevelErrorLimitDb);
        Assert.Equal(6, o.TimingGainLimitDb);
        Assert.Equal(8, o.Stretches);
        Assert.Equal(TimeSpan.FromSeconds(0.5), o.StretchLength);
        Assert.Equal(TimeSpan.FromMilliseconds(50), o.MaxSlide);
    }
}
