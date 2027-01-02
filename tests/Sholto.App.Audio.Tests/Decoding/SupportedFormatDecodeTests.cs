using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Tests.StemMixture;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Audio.Tests.Decoding;

/// <summary>
/// Every audio type the library accepts (the extensions in <c>TrackScanner</c>) has a fixture in <c>Fixtures/Decoding</c>
/// and decodes through the real <see cref="AudioDecoderFactory"/> lineup to the same content. FLAC, M4A, AAC and MP4
/// are ffmpeg only; WAV, AIFF and AIF are lossless through ffmpeg too, so they must come out sample for sample like the
/// WAV fixture. MP3, M4A, AAC and MP4 are lossy: length, loudness and envelope may differ a little, not more.
/// Needs ffmpeg (the lineup's first decoder for every format) and skips without it.
/// </summary>
public sealed class SupportedFormatDecodeTests
{
    private const int WindowSamples = 24000; // 0.25 s at the decoder's target format (48 kHz stereo)

    // Lossless: the same PCM in every container, so ffmpeg's resample of each is bit-identical.
    private static readonly string[] LosslessExtensions = [".wav", ".aiff", ".aif", ".flac"];
    // Lossy: encoder delay/padding moves the length a little, and the codec moves levels and peaks.
    private static readonly string[] LossyExtensions = [".mp3", ".m4a", ".aac", ".mp4"];

    // Source of truth: src/Sholto.App.Library/TrackScanner.cs.
    private static readonly string[] SupportedExtensions = [".wav", ".mp3", ".flac", ".aiff", ".aif", ".m4a", ".aac", ".mp4"];

    private static readonly string Folder = new RepoFolder().Combine("tests", "Sholto.App.Audio.Tests", "Fixtures", "Decoding");

    // The 44.1 kHz stereo WAV: the lossless files hold exactly this PCM, and the lossy ones are encodes of it.
    // (The other WAV fixture is 22.05 kHz mono, a different sound.)
    private static readonly string ReferenceWav = Path.Combine(Folder, "dnb-44100-stereo.wav");

    // 1 s at 48 kHz stereo, as the lineups decode it.
    private const int ReferenceSamples = 48000 * 2;
    private const int LengthToleranceSamples = 12000; // 0.25 s of stereo frames
    private const double RmsDbTolerance = 1.5;
    private const double WindowRmsDbTolerance = 2.0;
    private const double PeakTolerance = 0.2;

    [Fact]
    public void Every_supported_extension_has_a_fixture()
    {
        string[] found = FixtureFiles().Select(Extension).Distinct().Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(SupportedExtensions.Order(StringComparer.Ordinal), found);
    }

    [Fact]
    public void Every_fixture_decodes_through_the_lineup()
    {
        if (!new FfmpegOnPath().Available()) Assert.Skip("ffmpeg is not on PATH");
        IAudioFileDecoder lineup = Lineup();
        foreach (string path in FixtureFiles())
        {
            float[] pcm = lineup.Decode(path);
            Assert.False(pcm.Length == 0, $"{Path.GetFileName(path)} decoded to nothing");
            Assert.InRange(pcm.Length, ReferenceSamples - LengthToleranceSamples, ReferenceSamples + LengthToleranceSamples);
        }
    }

    [Fact]
    public void Lossless_formats_decode_exactly_like_the_wav_fixture()
    {
        if (!new FfmpegOnPath().Available()) Assert.Skip("ffmpeg is not on PATH");
        IAudioFileDecoder lineup = Lineup();
        float[] reference = lineup.Decode(ReferenceWav);
        Assert.Equal(ReferenceSamples, reference.Length);

        foreach (string extension in LosslessExtensions.Where(e => e != ".wav"))
        {
            string path = FixtureFor(extension);
            float[] pcm = lineup.Decode(path);
            Assert.Equal(reference.Length, pcm.Length);
            Assert.True(reference.AsSpan().SequenceEqual(pcm), $"{Path.GetFileName(path)}: samples differ from the WAV fixture");
        }
    }

    [Fact]
    public void Lossy_formats_match_the_wav_fixture_in_length_and_loudness()
    {
        if (!new FfmpegOnPath().Available()) Assert.Skip("ffmpeg is not on PATH");
        IAudioFileDecoder lineup = Lineup();
        float[] reference = lineup.Decode(ReferenceWav);

        foreach (string path in FixtureFiles().Where(p => LossyExtensions.Contains(Extension(p))))
        {
            string name = Path.GetFileName(path);
            float[] pcm = lineup.Decode(path);
            Assert.InRange(pcm.Length, ReferenceSamples - LengthToleranceSamples, ReferenceSamples + LengthToleranceSamples);

            double rmsDb = RmsDb(pcm);
            Assert.True(Math.Abs(rmsDb - RmsDb(reference)) <= RmsDbTolerance,
                $"{name}: RMS {rmsDb:F2} dBFS, WAV fixture {RmsDb(reference):F2} dBFS");

            double peak = pcm.Max(Math.Abs);
            double referencePeak = reference.Max(Math.Abs);
            Assert.True(Math.Abs(peak - referencePeak) <= PeakTolerance,
                $"{name}: peak {peak:F4}, WAV fixture {referencePeak:F4}");

            int windows = pcm.Length / WindowSamples;
            Assert.True(windows > 0, $"{name}: decoded too short");
            for (int w = 0; w < windows; w++)
            {
                double windowDb = RmsDb(pcm.AsSpan(w * WindowSamples, WindowSamples));
                double referenceDb = RmsDb(reference.AsSpan(w * WindowSamples, WindowSamples));
                Assert.True(Math.Abs(windowDb - referenceDb) <= WindowRmsDbTolerance,
                    $"{name}: window {w} RMS {windowDb:F2} dBFS, WAV fixture {referenceDb:F2} dBFS");
            }
        }
    }

    private static IAudioFileDecoder Lineup() =>
        new AudioDecoderFactory().Create(new FfmpegDecodeStrategy("ffmpeg"), new NAudioDecoding());

    private static string[] FixtureFiles() =>
        Directory.GetFiles(Folder)
            .Where(p => Path.GetExtension(p).ToLowerInvariant() is ".mp3" or ".wav" or ".aiff" or ".aif" or ".flac" or ".m4a" or ".aac" or ".mp4")
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static string FixtureFor(string extension) =>
        FixtureFiles().First(p => Extension(p) == extension);

    private static string Extension(string path) => Path.GetExtension(path).ToLowerInvariant();

    private static double RmsDb(ReadOnlySpan<float> pcm)
    {
        double energy = 0;
        foreach (float sample in pcm) energy += (double)sample * sample;
        return 10 * Math.Log10(energy / Math.Max(pcm.Length, 1) + 1e-300);
    }
}
