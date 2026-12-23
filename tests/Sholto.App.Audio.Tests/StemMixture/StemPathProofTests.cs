using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>
/// The audit's two proofs, on synthetic audio through the real decoders (needs ffmpeg; skips without it).
/// The "original" is a 44.1 kHz file decoded through the app's lineup; the stems are 44.1 kHz float WAVs,
/// as the stem worker writes them, decoded through <see cref="StemDecoder"/>. Before/after numbers go to
/// the test output.
/// </summary>
public sealed class StemPathProofTests(ITestOutputHelper output) : IDisposable
{
    private const int SourceRate = 44100;
    private readonly ITestOutputHelper _output = output;
    private readonly string _dir = Directory.CreateTempSubdirectory("sholto-stem-proof-").FullName;
    private readonly FloatWavFile _wav = new();
    private readonly TestSignals _signals = new();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static IAudioFileDecoder NewLineup() =>
        new AudioDecoderFactory().Create(new FfmpegDecodeStrategy("ffmpeg"), new FlacDecodeStrategy(new SoundFlow.Structs.AudioFormat()), new NAudioDecoding());

    // What develop decoded a WAV with before: NAudio's managed reader and WDL resampler.
    private static AudioFileDecoder OldWavPath() =>
        new([new WavDecodeStrategy(new NAudioDecoding())]);

    private static float[] Add(params float[][] parts)
    {
        var sum = new float[parts[0].Length];
        foreach (var p in parts)
            for (int i = 0; i < sum.Length; i++) sum[i] += p[i];
        return sum;
    }

    private static float[] Scale(float[] a, float k) => a.Select(x => x * k).ToArray();

    private static double RmsDb(ReadOnlySpan<float> a, int from, int count)
    {
        double e = 0;
        for (int i = from; i < from + count; i++) e += (double)a[i] * a[i];
        return 10 * Math.Log10(e / count + 1e-300);
    }

    private static float[] Play(StemMixDataProvider provider, int samples)
    {
        var buf = new float[samples];
        int filled = 0;
        while (filled < samples)
        {
            int read = provider.ReadBytes(buf.AsSpan(filled, Math.Min(4096, samples - filled)));
            if (read == 0) break;
            filled += read;
        }
        return buf;
    }

    private StemPaths WriteStems(float[] drums, float[] vocals, float[] bass, float[] other)
    {
        var paths = new StemPaths(
            Path.Combine(_dir, "drums.wav"), Path.Combine(_dir, "vocals.wav"),
            Path.Combine(_dir, "bass.wav"), Path.Combine(_dir, "other.wav"));
        _wav.Write(paths.Drums, drums, SourceRate);
        _wav.Write(paths.Vocals, vocals, SourceRate);
        _wav.Write(paths.Bass, bass, SourceRate);
        _wav.Write(paths.Other, other, SourceRate);
        // The stems are what a separation of today writes, manifest included.
        new StemSetManifestFile().Write(paths);
        return paths;
    }

    /// <summary>Residual of stem mode at every fader up against the decoded original, mid-file (away from the
    /// resampler's edges): (rms dBFS, peak dBFS).</summary>
    private static (double Rms, double Peak) Residual(float[] played, float[] original)
    {
        int from = 48000 * 2, to = Math.Min(played.Length, original.Length) - 48000 * 2;
        double e = 0, peak = 0;
        for (int i = from; i < to; i++)
        {
            double d = played[i] - original[i];
            e += d * d;
            peak = Math.Max(peak, Math.Abs(d));
        }
        return (10 * Math.Log10(e / (to - from) + 1e-300), 20 * Math.Log10(peak + 1e-300));
    }

    [Fact]
    public async Task Null_test_all_stems_up_plays_the_original()
    {
        if (!new FfmpegOnPath().Available()) return;

        const int frames = SourceRate * 6;
        var rng = new Random(3);
        var noise = new float[frames * 2];
        for (int i = 0; i < noise.Length; i++) noise[i] = (float)((rng.NextDouble() * 2 - 1) * 0.05);
        var bass = _signals.SineFrames(frames, 55, 0.3, SourceRate);
        var vocals = Add(_signals.SineFrames(frames, 440, 0.1, SourceRate), _signals.SineFrames(frames, 3000, 0.05, SourceRate));
        var drums = noise;
        var other = Add(_signals.SineFrames(frames, 12000, 0.05, SourceRate), _signals.SineFrames(frames, 16000, 0.05, SourceRate));
        string originalPath = Path.Combine(_dir, "original.wav");
        _wav.Write(originalPath, Add(drums, vocals, bass, other), SourceRate);

        // The model's estimate: each stem a little off, and the 16 kHz partial lost.
        var paths = WriteStems(Scale(drums, 0.9f), Scale(vocals, 0.95f), Scale(bass, 1.05f),
            _signals.SineFrames(frames, 12000, 0.04, SourceRate));

        var lineup = NewLineup();
        float[] original = lineup.Decode(originalPath);
        var providers = new PlaybackProviderFactoryBuilder().Build();

        var oldStems = await new StemDecoderBuilder().Build(OldWavPath()).DecodeAsync(paths);
        var before = Residual(Play(providers.CreateStems(oldStems, 48000), original.Length), original);

        var ffStems = await new StemDecoderBuilder().Build(lineup).DecodeAsync(paths);
        var ffOnly = Residual(Play(providers.CreateStems(ffStems, 48000), original.Length), original);

        var balancedStems = await new StemDecoderBuilder().Build(lineup).DecodeAsync(paths);
        var after = Residual(Play(providers.CreateStems(new StemMixtureBalancerBuilder().Build().Balance(balancedStems, original), 48000), original.Length), original);

        _output.WriteLine($"stem sum vs original, all faders up (rms / peak dBFS):");
        _output.WriteLine($"  before (NAudio stems, model stems):  {before.Rms:F1} / {before.Peak:F1}");
        _output.WriteLine($"  ffmpeg stems, model stems:           {ffOnly.Rms:F1} / {ffOnly.Peak:F1}");
        _output.WriteLine($"  after (ffmpeg, mixture-consistent):  {after.Rms:F1} / {after.Peak:F1}");
        Assert.True(after.Peak < -120, $"peak residual {after.Peak:F1} dBFS");
    }

    [Fact]
    public async Task Hf_level_stem_path_at_16k_matches_the_original()
    {
        if (!new FfmpegOnPath().Available()) return;

        const int frames = SourceRate * 3;
        var tone = _signals.SineFrames(frames, 16000, 0.5, SourceRate);
        string originalPath = Path.Combine(_dir, "original.wav");
        _wav.Write(originalPath, tone, SourceRate);
        var silence = new float[tone.Length];
        // The tone in the vocal stem alone, so the stem path is measured without mixture help.
        var paths = WriteStems(silence, tone, silence, silence);

        var lineup = NewLineup();
        float[] original = lineup.Decode(originalPath);
        double originalDb = RmsDb(original, 48000 * 2, 48000 * 2);

        var oldStems = await new StemDecoderBuilder().Build(OldWavPath()).DecodeAsync(paths);
        double beforeDb = RmsDb(oldStems.Vocals.Span, 48000 * 2, 48000 * 2) - originalDb;
        var newStems = await new StemDecoderBuilder().Build(lineup).DecodeAsync(paths);
        double afterDb = RmsDb(newStems.Vocals.Span, 48000 * 2, 48000 * 2) - originalDb;

        _output.WriteLine($"16 kHz stem level vs original: before (NAudio WDL) {beforeDb:+0.00;-0.00} dB, after (ffmpeg) {afterDb:+0.00;-0.00} dB");
        Assert.InRange(afterDb, -1.5, 1.5);
    }
}
