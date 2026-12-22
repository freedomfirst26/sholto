using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stems;
using Sholto.Data.VocalClash;
using Sholto.TestSupport.Logging;

namespace Sholto.App.Analysis.Tests.Analyzers.Vocals;

public class VocalRegionAnalyzerTests
{
    private const int Rate = 48000;
    private const int Channels = 2;
    private const double Seconds = 6.0;

    private readonly RecordingLogFactory _logs = new();
    private readonly WaveformPeakAnalyzer _peaks = new(
        new WaveformBandSplitterFactory(new BiquadFactory(), Options.Create(new WaveformBandOptions())),
        new WaveformPeaksFactory());

    private VocalRegionAnalyzer Analyzer() =>
        new(Options.Create(new VocalRegionOptions()), new VocalRegionMeter(Options.Create(new VocalRegionOptions())), _logs.Create("Deck"));

    private static float[] Silence() => new float[(int)(Seconds * Rate) * Channels];

    /// <summary>Adds a burst of [startSec, endSec) to an interleaved stereo buffer.</summary>
    private static void Add(float[] buf, double startSec, double endSec, Func<int, float> sample)
    {
        int a = (int)(startSec * Rate), b = (int)(endSec * Rate);
        for (int i = a; i < b; i++)
            for (int c = 0; c < Channels; c++) buf[i * Channels + c] += sample(i);
    }

    private static Func<int, float> Harmonic(double hz, float amp) =>
        i => amp * (float)(Math.Sin(2 * Math.PI * hz * i / Rate) + 0.5 * Math.Sin(4 * Math.PI * hz * i / Rate) + 0.25 * Math.Sin(6 * Math.PI * hz * i / Rate)) / 1.75f;

    private static Func<int, float> Noise(float amp, int seed)
    {
        var rng = new Random(seed);
        return _ => amp * (float)(rng.NextDouble() * 2 - 1);
    }

    private IReadOnlyList<VocalRegion> Run(float[] drums, float[] vocals, float[] bass, float[] other)
    {
        var stems = new StemSamples(drums, vocals, bass, other);
        var peaks = _peaks.Compute(vocals, Channels, Rate, normalizeBands: false);
        return Analyzer().Analyze(peaks, stems, Channels, Rate);
    }

    private static void AssertRegion(VocalRegion r, double start, double end)
    {
        Assert.InRange(r.StartSec, start - 0.1, start + 0.1);
        Assert.InRange(r.EndSec, end - 0.1, end + 0.1);
    }

    [Fact]
    public void A_vocal_stem_forty_db_under_the_mix_gives_no_regions()
    {
        var drums = Silence(); Add(drums, 0, Seconds, Noise(0.3f, 1));
        var vocals = Silence(); Add(vocals, 1, 3, Harmonic(220, 0.003f));

        Assert.Empty(Run(drums, vocals, Silence(), Silence()));
    }

    [Fact]
    public void A_harmonic_tone_six_db_under_the_mix_gives_one_region()
    {
        var other = Silence(); Add(other, 1, 3, Noise(0.1f, 2));
        var vocals = Silence(); Add(vocals, 1, 3, Harmonic(220, 0.1f));

        var regions = Run(Silence(), vocals, Silence(), other);

        var r = Assert.Single(regions);
        AssertRegion(r, 1, 3);
    }

    [Fact]
    public void A_white_noise_burst_six_db_under_the_mix_gives_no_regions()
    {
        var drums = Silence(); Add(drums, 1, 3, Noise(0.2f, 3));
        var vocals = Silence(); Add(vocals, 1, 3, Noise(0.1f, 4));

        Assert.Empty(Run(drums, vocals, Silence(), Silence()));
    }

    [Fact]
    public void A_tone_twenty_five_db_under_the_mix_gives_no_regions()
    {
        var drums = Silence(); Add(drums, 1, 3, Noise(0.5f, 5));
        var vocals = Silence(); Add(vocals, 1, 3, Harmonic(220, 0.01f));

        Assert.Empty(Run(drums, vocals, Silence(), Silence()));
    }

    [Fact]
    public void Gaps_up_to_the_merge_gap_are_bridged_and_short_bursts_dropped()
    {
        var other = Silence(); Add(other, 0, Seconds, Noise(0.05f, 6));
        var vocals = Silence();
        Add(vocals, 1.0, 2.0, Harmonic(220, 0.1f));
        Add(vocals, 2.15, 3.0, Harmonic(220, 0.1f));   // 0.15 s gap: bridged
        Add(vocals, 4.0, 4.04, Harmonic(220, 0.1f));   // 0.04 s: too short

        var regions = Run(Silence(), vocals, Silence(), other);

        var r = Assert.Single(regions);
        AssertRegion(r, 1.0, 3.0);
    }

    [Fact]
    public void Each_load_logs_one_line_with_the_counts()
    {
        var drums = Silence(); Add(drums, 1, 3, Noise(0.2f, 7));
        var vocals = Silence(); Add(vocals, 1, 3, Noise(0.1f, 8));

        Run(drums, vocals, Silence(), Silence());

        var line = Assert.Single(_logs.Lines);
        Assert.Contains("vocal regions: kept 0, dropped 0 quiet, 1 unpitched", line.Message);
    }

    [Fact]
    public void The_meter_reports_the_vocal_to_mix_level_within_a_tenth_of_a_db()
    {
        // Vocal is a constant-amplitude square wave 0.1; the rest of the mix adds a square 0.2: mix RMS 0.3, ratio 20log10(1/3).
        var vocals = Silence(); Add(vocals, 1, 3, i => (i / 100) % 2 == 0 ? 0.1f : -0.1f);
        var drums = Silence(); Add(drums, 1, 3, i => (i / 100) % 2 == 0 ? 0.2f : -0.2f);
        var stems = new StemSamples(drums, vocals, Silence(), Silence());

        var m = new VocalRegionMeter(Options.Create(new VocalRegionOptions())).Measure(stems, Channels, Rate, new VocalRegion(1.5, 2.5));

        Assert.Equal(20 * Math.Log10(1.0 / 3.0), m.VocalToMixDb, 0.1);
    }
}
