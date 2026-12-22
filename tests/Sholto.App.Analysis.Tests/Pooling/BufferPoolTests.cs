using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Analysis.Tests.Pooling;

public class BufferPoolTests
{
    private static BufferPool<float> Pool(int maxIdle = 6) =>
        new(Options.Create(new BufferPoolOptions { MaxIdleBuffers = maxIdle }));

    [Fact]
    public void A_released_array_is_handed_out_again()
    {
        var pool = Pool();
        var first = pool.Rent(1000);
        var array = first.Segment.Array;
        first.Release();

        var second = pool.Rent(800);

        Assert.Same(array, second.Segment.Array);
        Assert.Equal(800, second.Length);
    }

    [Fact]
    public void A_new_array_is_never_smaller_than_the_largest_seen()
    {
        var pool = Pool();
        var big = pool.Rent(5000);

        var small = pool.Rent(100);

        Assert.Equal(5000, small.Capacity);
        Assert.Equal(100, small.Length);
        big.Release();
        small.Release();
    }

    [Fact]
    public void Rent_picks_the_smallest_kept_array_that_fits()
    {
        var pool = Pool();
        var adoptedSmall = pool.Adopt(new float[300]);
        var adoptedLarge = pool.Adopt(new float[900]);
        var small = adoptedSmall.Segment.Array;
        adoptedLarge.Release();
        adoptedSmall.Release();

        Assert.Same(small, pool.Rent(200).Segment.Array);
    }

    [Fact]
    public void Past_the_idle_limit_the_smallest_array_is_dropped()
    {
        var pool = Pool(maxIdle: 2);
        var a = pool.Adopt(new float[100]);
        var b = pool.Adopt(new float[200]);
        var c = pool.Adopt(new float[300]);
        a.Release();
        b.Release();
        c.Release();

        Assert.Equal(2, pool.IdleCount);
        Assert.Equal(200, pool.Rent(150).Capacity);
        Assert.Equal(300, pool.Rent(150).Capacity);
    }

    [Fact]
    public void A_buffer_still_retained_is_not_handed_out()
    {
        var pool = Pool();
        var buffer = pool.Rent(100);
        buffer.Retain();
        buffer.Release();

        Assert.Equal(0, pool.IdleCount);
        buffer.Release();
        Assert.Equal(1, pool.IdleCount);
    }

    private static BufferPool<float> PoolKeepingUpTo(int maxPooledLength) =>
        new(Options.Create(new BufferPoolOptions { MaxPooledLength = maxPooledLength }));

    [Fact]
    public void An_array_past_the_length_limit_is_not_kept()
    {
        var pool = PoolKeepingUpTo(1000);
        pool.Rent(1001).Release();
        pool.Adopt(new float[5000]).Release();

        Assert.Equal(0, pool.IdleCount);
    }

    [Fact]
    public void An_array_exactly_at_the_length_limit_is_kept()
    {
        var pool = PoolKeepingUpTo(1000);
        pool.Rent(1000).Release();

        Assert.Equal(1, pool.IdleCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void After_one_very_long_track_a_normal_rent_is_normal_sized(bool adopted)
    {
        var pool = PoolKeepingUpTo(1000);
        pool.Rent(300).Release();
        var longTrack = adopted ? pool.Adopt(new float[5000]) : pool.Rent(5000);

        Assert.Equal(5000, longTrack.Length);
        Assert.Equal(300, pool.Rent(200).Capacity); // the kept one
        Assert.Equal(300, pool.Rent(200).Capacity); // a new one, sized by the normal track
        longTrack.Release();
        Assert.Equal(300, pool.Rent(200).Capacity);
    }

    [Fact]
    public void A_very_long_track_does_not_push_normal_arrays_out()
    {
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions { MaxIdleBuffers = 1, MaxPooledLength = 1000 }));
        var normal = pool.Rent(300);
        var array = normal.Segment.Array;
        var longTrack = pool.Rent(5000);
        normal.Release();
        longTrack.Release();

        Assert.Same(array, pool.Rent(200).Segment.Array);
    }

    [Fact]
    public void Options_default_to_fifteen_minutes_of_stereo_as_the_longest_kept_array() =>
        Assert.Equal(86_400_000, new BufferPoolOptions().MaxPooledLength);

    [Fact]
    public void Options_default_to_six_idle_buffers() => Assert.Equal(6, new BufferPoolOptions().MaxIdleBuffers);
}
