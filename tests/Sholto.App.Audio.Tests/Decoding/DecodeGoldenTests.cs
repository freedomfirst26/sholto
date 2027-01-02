using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Audio.Decoding;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Audio.Tests.Decoding;

/// <summary>
/// Fingerprints of what the in-process decoders produce for <c>Fixtures/Decoding/*</c>: NLayer for MP3, NAudio's
/// managed readers and WDL resampler for WAV/AIFF. These are the fallbacks used when ffmpeg is missing or rejects a
/// file, and nothing else says what they output. <c>decode-golden.json</c> holds the numbers captured before a
/// dependency bump; this test runs after the bump and fails if the output moved.
///
/// <para>Re-capture after an intended change (a dependency version that deliberately changes the decode, or new
/// fixtures): <c>SHOLTO_UPDATE_DECODE_GOLDEN=1 dotnet test --project tests/Sholto.App.Audio.Tests -c Release</c>,
/// then commit <c>decode-golden.json</c> with the fixture change and say so in the changelog.</para>
/// </summary>
public sealed class DecodeGoldenTests
{
    private const string UpdateVariable = "SHOLTO_UPDATE_DECODE_GOLDEN";

    // 0.25 s at the decoder's target format (48 kHz stereo): an envelope/level change in any part of the file shows.
    private const int WindowSamples = 24000;
    // Sparse raw samples at a fixed stride: catches a waveform/phase change the level numbers would average away.
    private const int SpotCount = 48;

    // Same packages on the same architecture match exactly or near enough; the slack absorbs across-machine float
    // differences while still catching a decoder or resampler regression (those move levels by tenths of a dB and
    // samples by far more than these numbers).
    private const double PeakTolerance = 0.002;
    private const double RmsDbTolerance = 0.05;
    private const double SpotTolerance = 0.002;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };
    private static readonly string Folder = new RepoFolder().Combine("tests", "Sholto.App.Audio.Tests", "Fixtures", "Decoding");
    private static readonly string GoldenPath = Path.Combine(Folder, "decode-golden.json");

    private sealed record Spot(int Index, float Value);

    private sealed record Fingerprint(
        string File, string Decoder, int SampleCount, double Peak, double RmsDb, double[] WindowRmsDb, Spot[] Spots);

    private sealed record Golden(Fingerprint[] Fixtures);

    [Fact]
    public void Every_in_process_decode_matches_the_golden_fingerprints()
    {
        var fingerprints = FixtureFiles().Select(path =>
        {
            float[] pcm = StrategyFor(path).Decode(path);
            return FingerprintOf(Path.GetFileName(path), pcm);
        }).ToArray();

        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(GoldenPath, JsonSerializer.Serialize(new Golden(fingerprints), Json) + "\n");
            return;
        }

        Golden golden = JsonSerializer.Deserialize<Golden>(File.ReadAllText(GoldenPath), Json)!;
        var expected = golden.Fixtures.ToDictionary(f => f.File);
        var actual = fingerprints.ToDictionary(f => f.File);
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal), actual.Keys.Order(StringComparer.Ordinal));

        var failures = new List<string>();
        foreach (var fingerprint in fingerprints)
            Compare(expected[fingerprint.File], fingerprint, failures);
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }

    /// <summary>Every extension the in-process decoders handle (NLayer: mp3; NAudio: wav/aiff/aif) needs at least
    /// one fixture and one golden fingerprint, so a new format or a renamed fixture cannot quietly drop out.</summary>
    [Fact]
    public void Every_in_process_extension_has_a_fixture_and_a_golden_fingerprint()
    {
        string[] required = [".aif", ".aiff", ".mp3", ".wav"];
        string[] fixtures = FixtureFiles().Select(Extension).Distinct().Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(required, fixtures);

        string[] golden = Environment.GetEnvironmentVariable(UpdateVariable) == "1"
            ? fixtures
            : JsonSerializer.Deserialize<Golden>(File.ReadAllText(GoldenPath), Json)!.Fixtures.Select(f => Extension(f.File)).Distinct().Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(required, golden);
    }

    [Fact]
    public void Pooled_and_plain_decode_hold_the_same_samples()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        foreach (string path in FixtureFiles())
        {
            var strategy = StrategyFor(path);
            float[] plain = strategy.Decode(path);
            var pooled = strategy.DecodeInto(path, pool);
            try
            {
                Assert.Equal(plain.Length, pooled.Length);
                Assert.True(pooled.Span.SequenceEqual(plain),
                    $"{Path.GetFileName(path)}: pooled decode differs from the plain decode");
            }
            finally
            {
                pooled.Release();
            }
        }
    }

    private static string[] FixtureFiles() =>
        Directory.GetFiles(Folder).Where(IsFixture).Order(StringComparer.Ordinal).ToArray();

    private static bool IsFixture(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".wav" or ".aiff" or ".aif";

    private static string Extension(string path) => Path.GetExtension(path).ToLowerInvariant();

    private static IAudioDecodeStrategy StrategyFor(string path)
    {
        var naudio = new NAudioDecoding();
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp3" => new Mp3DecodeStrategy(naudio),
            ".wav" or ".aiff" or ".aif" => new WavDecodeStrategy(naudio),
            _ => throw new NotSupportedException(path),
        };
    }

    private static Fingerprint FingerprintOf(string name, float[] pcm)
    {
        string decoder = Path.GetExtension(name).ToLowerInvariant() == ".mp3" ? "nlayer" : "naudio";

        double peak = 0;
        double energy = 0;
        foreach (float sample in pcm)
        {
            double v = sample;
            peak = Math.Max(peak, Math.Abs(v));
            energy += v * v;
        }

        double rmsDb = 10 * Math.Log10(energy / Math.Max(pcm.Length, 1) + 1e-300);

        int windows = pcm.Length / WindowSamples;
        var windowRmsDb = new double[windows];
        for (int w = 0; w < windows; w++)
        {
            double e = 0;
            for (int i = w * WindowSamples; i < (w + 1) * WindowSamples; i++)
                e += (double)pcm[i] * pcm[i];
            windowRmsDb[w] = Round(10 * Math.Log10(e / WindowSamples + 1e-300));
        }

        int stride = Math.Max(1, pcm.Length / (SpotCount + 1));
        var spots = new Spot[SpotCount];
        for (int k = 0; k < SpotCount; k++)
        {
            int index = (k + 1) * stride;
            spots[k] = new Spot(index, pcm[index]);
        }

        return new Fingerprint(name, decoder, pcm.Length, Round(peak), Round(rmsDb), windowRmsDb, spots);
    }

    private static double Round(double value) => Math.Round(value, 4);

    private static void Compare(Fingerprint expected, Fingerprint actual, List<string> failures)
    {
        string who = $"{expected.File} ({actual.Decoder})";

        if (expected.Decoder != actual.Decoder || expected.SampleCount != actual.SampleCount)
            failures.Add($"{who}: sample count {actual.SampleCount}, golden {expected.SampleCount} ({expected.Decoder})");

        if (Math.Abs(expected.Peak - actual.Peak) > PeakTolerance)
            failures.Add($"{who}: peak {actual.Peak:F4}, golden {expected.Peak:F4}");

        if (Math.Abs(expected.RmsDb - actual.RmsDb) > RmsDbTolerance)
            failures.Add($"{who}: RMS {actual.RmsDb:F2} dBFS, golden {expected.RmsDb:F2} dBFS");

        if (expected.WindowRmsDb.Length != actual.WindowRmsDb.Length)
        {
            failures.Add($"{who}: {actual.WindowRmsDb.Length} RMS windows, golden {expected.WindowRmsDb.Length}");
        }
        else
        {
            for (int w = 0; w < expected.WindowRmsDb.Length; w++)
                if (Math.Abs(expected.WindowRmsDb[w] - actual.WindowRmsDb[w]) > RmsDbTolerance)
                    failures.Add($"{who}: window {w} RMS {actual.WindowRmsDb[w]:F2} dBFS, golden {expected.WindowRmsDb[w]:F2} dBFS");
        }

        if (expected.Spots.Length != actual.Spots.Length)
        {
            failures.Add($"{who}: {actual.Spots.Length} spot samples, golden {expected.Spots.Length}");
            return;
        }

        int spotFailures = 0;
        for (int k = 0; k < expected.Spots.Length; k++)
        {
            Spot e = expected.Spots[k];
            Spot a = actual.Spots[k];
            if (e.Index != a.Index || Math.Abs(e.Value - a.Value) > SpotTolerance)
            {
                if (spotFailures++ < 3)
                    failures.Add($"{who}: sample[{a.Index}] = {a.Value:F5}, golden sample[{e.Index}] = {e.Value:F5}");
            }
        }
        if (spotFailures > 3)
            failures.Add($"{who}: {spotFailures} spot samples differ in all");
    }
}
