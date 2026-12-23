using Sholto.Data.Logging;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>What the model produced is what the deck plays, however loud it was.</summary>
public sealed class StemLevelTests(ITestOutputHelper output) : IDisposable
{
    private readonly ITestOutputHelper _output = output;
    private readonly StemRoundTripRig _rig = new();
    private readonly LoudTrack _track = new(seconds: 6);

    public void Dispose() => _rig.Dispose();

    private static float Peak(ReadOnlySpan<float> samples)
    {
        float peak = 0;
        foreach (float s in samples) peak = Math.Max(peak, Math.Abs(s));
        return peak;
    }

    private static double Db(ReadOnlySpan<float> error, ReadOnlySpan<float> reference)
    {
        double e = 0, r = 0;
        for (int i = 0; i < error.Length; i++) { e += (double)error[i] * error[i]; r += (double)reference[i] * reference[i]; }
        return 10 * Math.Log10(e / r + 1e-300);
    }

    [Fact]
    public async Task Drums_louder_than_full_scale_keep_their_level()
    {
        _rig.Write(_track.Stems);

        var stems = await _rig.ReadStems();

        var expected = _rig.AtDeckRate(_track.Part(0));
        var error = new float[expected.Length];
        for (int i = 0; i < error.Length; i++) error[i] = stems.Drums.Span[i] - expected[i];
        _output.WriteLine($"drums peak {Peak(stems.Drums.Span):F3} (model {Peak(expected):F3}), error {Db(error, expected):F1} dB");
        Assert.InRange(Peak(stems.Drums.Span), Peak(expected) - 0.001f, Peak(expected) + 0.001f);
        Assert.True(Db(error, expected) < -70);
    }

    [Fact]
    public async Task Muting_the_drums_of_a_loud_track_removes_them()
    {
        _rig.Write(_track.Stems);
        var mixture = _rig.AtDeckRate(_track.Mixture());

        var stems = _rig.Balance(await _rig.ReadStems(), mixture);

        // Played with the drums muted, less what should be left: whatever remains is drums.
        var drums = _rig.AtDeckRate(_track.Part(0));
        var left = new float[drums.Length];
        for (int i = 0; i < left.Length; i++)
            left[i] = stems.Vocals.Span[i] + stems.Bass.Span[i] + stems.Other.Span[i] - (mixture[i] - drums[i]);
        _output.WriteLine($"drums left with the drums muted: {Db(left, drums):F1} dB");
        Assert.True(Db(left, drums) < -30, $"{Db(left, drums):F1} dB of the drums still plays");
    }

    [Fact]
    public async Task All_stems_up_plays_the_track_exactly()
    {
        _rig.Write(_track.Stems);
        var mixture = _rig.AtDeckRate(_track.Mixture());

        var stems = _rig.Balance(await _rig.ReadStems(), mixture);

        var error = new float[mixture.Length];
        for (int i = 0; i < error.Length; i++)
            error[i] = stems.Drums.Span[i] + stems.Vocals.Span[i] + stems.Bass.Span[i] + stems.Other.Span[i] - mixture[i];
        _output.WriteLine($"all stems up against the track: worst sample {Peak(error):E2}");
        Assert.True(Peak(error) < 1e-6f);
    }

    [Fact]
    public async Task Stems_25_ms_late_are_not_subtracted_from_the_track()
    {
        const int late = 1203 * 2;
        _rig.Write(_track.Stems);
        var mixture = _rig.AtDeckRate(_track.Mixture());
        var stems = await _rig.ReadStems();
        foreach (var stem in new[] { stems.Drums, stems.Vocals, stems.Bass, stems.Other })
        {
            stem.Span[..^late].CopyTo(stem.Span[late..]);
            stem.Span[..late].Clear();
        }
        var modelOther = stems.Other.Span.ToArray();

        _rig.Balance(stems, mixture);

        Assert.True(modelOther.AsSpan().SequenceEqual(stems.Other.Span), "the track was subtracted from stems that do not line up with it");
        var warning = Assert.Single(_rig.Logs.Lines, line => line.Level == LogLevel.Warn);
        _output.WriteLine(warning.Message);
        Assert.Contains("stems 1203 samples late", warning.Message);
    }

    [Fact]
    public async Task Stems_without_a_manifest_are_never_subtracted_from_the_track()
    {
        _rig.Write(_track.Stems);
        File.Delete(_rig.Paths.Manifest);
        var mixture = _rig.AtDeckRate(_track.Mixture());
        var stems = await _rig.ReadStems();
        var modelOther = stems.Other.Span.ToArray();

        _rig.Balance(stems, mixture);

        Assert.False(stems.AtTrueLevel);
        Assert.True(modelOther.AsSpan().SequenceEqual(stems.Other.Span));
    }
}
