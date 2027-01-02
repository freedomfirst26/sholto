using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests.Pooling;

/// <summary>ffmpeg's raw sample output read into a pooled buffer.</summary>
public class PooledSampleStreamTests
{
    private static BufferPool<float> Pool(int maxPooledLength) =>
        new(Options.Create(new BufferPoolOptions { MaxPooledLength = maxPooledLength }));

    private static float[] Ramp(int length)
    {
        var samples = new float[length];
        for (int i = 0; i < length; i++) samples[i] = i;
        return samples;
    }

    // Asking for the whole free array as bytes throws once it holds more than int.MaxValue bytes (93 minutes of stereo), so the
    // reader must never ask for more than a block, however long the array it was handed.
    [Fact]
    public void Each_read_asks_for_one_block_however_long_the_array_is()
    {
        var pool = Pool(3_000_000);
        pool.Adopt(new float[2_000_000]).Release();
        using var stream = new RecordingSampleStream(Ramp(100_000), chunkBytes: 65_536);

        var read = stream.ReadSamplesInto(pool);

        Assert.Equal(2_000_000, read.Capacity);
        Assert.Equal(262_144, stream.LargestRequest);
    }

    [Fact]
    public void Samples_split_across_reads_and_growth_arrive_whole()
    {
        var samples = Ramp(1_300_000); // past the first array (1 << 20), so the buffer grows once
        using var stream = new RecordingSampleStream(samples, chunkBytes: 65_535);

        var read = stream.ReadSamplesInto(Pool(3_000_000));

        Assert.True(read.Span.SequenceEqual(samples));
    }

    [Fact]
    public void Samples_reports_how_many_samples_are_read_after_each_block()
    {
        var samples = Ramp(150_000);
        using var stream = new RecordingSampleStream(samples, chunkBytes: 65_536);
        var reported = new List<long>();

        var read = stream.ReadSamplesInto(Pool(3_000_000), reported.Add);

        Assert.NotEmpty(reported);
        Assert.True(reported.SequenceEqual(reported.OrderBy(x => x)), "progress went backwards");
        Assert.Equal((long)read.Length, reported[^1]);
    }

    [Fact]
    public void A_track_that_fits_the_pool_limit_grows_into_an_array_the_pool_keeps()
    {
        var pool = Pool(1_400_000); // the growth step after 1 << 20 is 1 572 864
        using var stream = new RecordingSampleStream(Ramp(1_300_000), chunkBytes: 65_536);

        var read = stream.ReadSamplesInto(pool);

        Assert.Equal(1_400_000, read.Capacity);
        int idle = pool.IdleCount;
        read.Release();
        Assert.Equal(idle + 1, pool.IdleCount);
    }

    [Fact]
    public void A_track_past_the_pool_limit_still_reads_whole_and_is_not_kept()
    {
        var pool = Pool(1_100_000);
        var samples = Ramp(1_300_000);
        using var stream = new RecordingSampleStream(samples, chunkBytes: 65_536);

        var read = stream.ReadSamplesInto(pool);

        Assert.True(read.Span.SequenceEqual(samples));
        int idle = pool.IdleCount;
        read.Release();
        Assert.Equal(idle, pool.IdleCount);
        Assert.InRange(pool.Rent(100).Capacity, 100, 1_100_000);
    }
}
