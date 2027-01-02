using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests.Pooling;

public sealed class PooledDecodeTests : IDisposable
{
    private readonly string _wav = Path.Combine(Path.GetTempPath(), $"sholto-pooled-decode-{Guid.NewGuid():N}.wav");
    private readonly AudioFileDecoder _decoder;

    public PooledDecodeTests()
    {
        var naudio = new NAudioDecoding();
        _decoder = new AudioFileDecoder([new WavDecodeStrategy(naudio)]);
        WriteWav(_wav, seconds: 10);
    }

    public void Dispose() => File.Delete(_wav);

    private static void WriteWav(string path, int seconds)
    {
        const int rate = 48000;
        int frames = rate * seconds;
        using var bw = new BinaryWriter(File.Create(path));
        bw.Write("RIFF"u8); bw.Write(36 + frames * 4); bw.Write("WAVE"u8);
        bw.Write("fmt "u8); bw.Write(16); bw.Write((short)1); bw.Write((short)2);
        bw.Write(rate); bw.Write(rate * 4); bw.Write((short)4); bw.Write((short)16);
        bw.Write("data"u8); bw.Write(frames * 4);
        for (int i = 0; i < frames; i++)
        {
            short v = (short)(Math.Sin(i * 0.05) * 12000);
            bw.Write(v); bw.Write((short)-v);
        }
    }

    [Fact]
    public void A_pooled_decode_holds_the_same_samples_as_a_plain_one()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var plain = _decoder.Decode(_wav);

        var pooled = _decoder.DecodeInto(_wav, pool).Samples;

        Assert.Equal(plain.Length, pooled.Length);
        Assert.True(pooled.Span.SequenceEqual(plain));
    }

    [Fact]
    public void A_pooled_decode_says_what_it_decoded()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));

        var audio = _decoder.DecodeInto(_wav, pool);

        Assert.Equal(48000, audio.SampleRate);
        Assert.Equal(2, audio.Channels);
        Assert.Equal(480_000, audio.Frames);
    }

    [Fact]
    public void A_wav_decode_reports_its_samples_through_NAudio()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var reported = new List<long>();

        var audio = _decoder.DecodeInto(_wav, pool, reported.Add);

        try
        {
            Assert.NotEmpty(reported);
            Assert.Equal((long)audio.Samples.Length, reported[^1]);
        }
        finally
        {
            audio.Samples.Release();
        }
    }

    [Fact]
    public void Once_the_pool_holds_an_array_a_decode_allocates_no_track_sized_array()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        _decoder.DecodeInto(_wav, pool).Samples.Release();

        long before = GC.GetAllocatedBytesForCurrentThread();
        var again = _decoder.DecodeInto(_wav, pool);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // The track is 10 s of 48 kHz stereo floats, 3.8 MB; reading it reuses the kept array.
        Assert.True(allocated < 1_000_000, $"decode allocated {allocated} bytes");
        again.Samples.Release();
    }
}
