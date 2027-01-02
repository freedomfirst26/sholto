using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests.Stems;

public sealed class StemDecoderProgressTests
{
    [Fact]
    public async Task Decoding_stems_reports_progress_until_done()
    {
        var reported = new List<double>();
        var decoder = new StemDecoder(
            new ReportingDecoder(),
            new PoolBackgroundWork(),
            new BufferPool<float>(Options.Create(new BufferPoolOptions())),
            new FakeManifest());
        var paths = new StemPaths("/tmp/x/vocals.wav", "/tmp/x/drums.wav", "/tmp/x/bass.wav", "/tmp/x/other.wav");

        var stems = await decoder.DecodeAsync(paths, progress: reported.Add);

        try
        {
            Assert.NotEmpty(reported);
            Assert.True(reported.SequenceEqual(reported.OrderBy(p => p)), "progress went backwards");
            Assert.All(reported, p => Assert.InRange(p, 0, 1));
            Assert.Contains(reported, p => p > 0 && p < 1);
            Assert.Equal(1.0, reported[^1]);
        }
        finally
        {
            stems.Release();
        }
    }

    private sealed class ReportingDecoder : IAudioFileDecoder
    {
        public float[] Decode(string filePath) => [];

        public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
            throw new NotSupportedException();

        public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool, Action<long>? onSamples)
        {
            var samples = pool.Adopt(new float[400]);
            onSamples?.Invoke(100);
            onSamples?.Invoke(200);
            onSamples?.Invoke(300);
            onSamples?.Invoke(400);
            return new AudioSamples(samples, AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
        }
    }

    private sealed class FakeManifest : IStemManifestFile
    {
        public StemSetManifest? Read(StemPaths stems) => new(
            StemManifestFile.FormatVersion, "test", "test", 48000, 200,
            new Dictionary<string, float> { ["drums"] = 1, ["vocals"] = 1, ["bass"] = 1, ["other"] = 1 });

        public void Write(StemPaths stems, StemSetManifest manifest) { }
    }
}