using Sholto.App.Analysis.Analyzers.Loudness;

namespace Sholto.App.Analysis.Tests.Analyzers.Loudness;

/// <summary>The EBU Tech 3341 reference points: a stereo 1 kHz sine at -23 dBFS reads -23 LUFS, the gate drops silence,
/// and the sample rate does not change the answer.</summary>
public class LoudnessAnalyzerTests
{
    private readonly LoudnessAnalyzer _analyzer = new();

    private float[] Sine(double dbfs, double seconds, int sampleRate, double hz = 1000.0)
    {
        double amplitude = Math.Pow(10, dbfs / 20);
        int frames = (int)(seconds * sampleRate);
        var samples = new float[frames * 2];
        for (int i = 0; i < frames; i++)
        {
            float s = (float)(amplitude * Math.Sin(2 * Math.PI * hz * i / sampleRate));
            samples[2 * i] = s;
            samples[2 * i + 1] = s;
        }
        return samples;
    }

    [Theory]
    [InlineData(-23.0)]
    [InlineData(-33.0)]
    [InlineData(-6.0)]
    public void A_stereo_1k_sine_reads_its_level_in_lufs(double dbfs) =>
        Assert.Equal(dbfs, _analyzer.Measure(Sine(dbfs, 20, 48000), 2, 48000)!.Value, 1);

    [Fact]
    public void The_sample_rate_does_not_change_the_reading() =>
        Assert.Equal(-23.0, _analyzer.Measure(Sine(-23, 20, 44100), 2, 44100)!.Value, 1);

    [Fact]
    public void Silence_between_the_music_is_gated_out()
    {
        var tone = Sine(-20, 10, 48000);
        var withSilence = new float[tone.Length * 3];
        tone.CopyTo(withSilence, tone.Length);   // 10 s silence, 10 s tone, 10 s silence

        // The 400 ms blocks that straddle the tone's edges pass the gates half-filled, pulling ~0.1 LU, as on any meter.
        Assert.Equal(-20.0, _analyzer.Measure(withSilence, 2, 48000)!.Value, 0.2);
    }

    [Fact]
    public void A_quiet_passage_more_than_10_LU_down_is_gated_out()
    {
        var loud = Sine(-10, 10, 48000);
        var quiet = Sine(-40, 10, 48000);   // 30 LU under: relative gate drops it
        var both = loud.Concat(quiet).ToArray();

        Assert.Equal(-10.0, _analyzer.Measure(both, 2, 48000)!.Value, 0.2);
    }

    [Fact]
    public void Ten_db_quieter_reads_ten_lu_lower()
    {
        double loud = _analyzer.Measure(Sine(-8, 10, 48000, 220), 2, 48000)!.Value;
        double quiet = _analyzer.Measure(Sine(-18, 10, 48000, 220), 2, 48000)!.Value;

        Assert.Equal(10.0, loud - quiet, 2);
    }

    [Fact]
    public void Silence_has_no_loudness() =>
        Assert.Null(_analyzer.Measure(new float[48000 * 2 * 5], 2, 48000));

    [Fact]
    public void Less_than_one_block_has_no_loudness() =>
        Assert.Null(_analyzer.Measure(Sine(-10, 0.2, 48000), 2, 48000));
}
