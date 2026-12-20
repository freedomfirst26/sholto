using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis.Tests.Samples;

public class SampleBufferPoolTests
{
    private static SampleBufferPool Pool(int maxIdle = 6) =>
        new(Options.Create(new SampleBufferPoolOptions { MaxIdleBuffers = maxIdle }));

    [Fact]
    public void A_released_array_is_handed_out_again()
    {
        var pool = Pool();
        var first = pool.Rent(1000);
        var array = first.Array;
        first.Release();

        var second = pool.Rent(800);

        Assert.Same(array, second.Array);
        Assert.Equal(800, second.Length);
    }

    [Fact]
    public void A_new_array_is_never_smaller_than_the_largest_seen()
    {
        var pool = Pool();
        var big = pool.Rent(5000);

        var small = pool.Rent(100);

        Assert.Equal(5000, small.Array.Length);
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
        var small = adoptedSmall.Array;
        adoptedLarge.Release();
        adoptedSmall.Release();

        Assert.Same(small, pool.Rent(200).Array);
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
        Assert.Equal(200, pool.Rent(150).Array.Length);
        Assert.Equal(300, pool.Rent(150).Array.Length);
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

    [Fact]
    public void Options_default_to_six_idle_buffers() => Assert.Equal(6, new SampleBufferPoolOptions().MaxIdleBuffers);
}
