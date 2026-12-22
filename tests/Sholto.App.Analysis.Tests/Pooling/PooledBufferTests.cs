using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Analysis.Tests.Pooling;

public class PooledBufferTests
{
    private readonly BufferPool<float> _pool = new(Options.Create(new BufferPoolOptions()));

    [Fact]
    public void An_exact_array_is_its_own_exact_copy()
    {
        var samples = new float[] { 1, 2, 3 };
        Assert.Same(samples, new PooledBuffer<float>(samples).ToExactArray());
    }

    [Fact]
    public void A_longer_array_is_trimmed_to_its_length_in_a_copy()
    {
        var buffer = new PooledBuffer<float>([1, 2, 3, 99], 3, pool: null);

        Assert.Equal([1f, 2f, 3f], buffer.ToExactArray());
    }

    [Fact]
    public void Every_view_is_as_long_as_the_valid_part_not_the_array()
    {
        var buffer = new PooledBuffer<float>([1, 2, 3, 99], 3, pool: null);

        Assert.Equal(4, buffer.Capacity);
        Assert.Equal(3, buffer.Length);
        Assert.Equal(3, buffer.Span.Length);
        Assert.Equal(3, buffer.Memory.Length);
        Assert.Equal(3, buffer.Segment.Count);
    }

    [Fact]
    public void Setting_the_length_resizes_every_view()
    {
        var buffer = new PooledBuffer<float>(new float[4]);

        buffer.SetLength(2);

        Assert.Equal(2, buffer.Length);
        Assert.Equal(2, buffer.Span.Length);
        Assert.Equal(2, buffer.Memory.Length);
        Assert.Equal(2, buffer.Segment.Count);
    }

    [Fact]
    public void The_length_stays_between_zero_and_the_capacity()
    {
        var buffer = new PooledBuffer<float>(new float[4]);

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetLength(buffer.Capacity + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetLength(-1));
        Assert.Equal(4, buffer.Length);
    }

    [Fact]
    public void Releasing_returns_the_array_to_the_pool_once()
    {
        var buffer = _pool.Rent(100);
        var array = buffer.Segment.Array;

        buffer.Release();

        Assert.Equal(1, _pool.IdleCount);
        Assert.Same(array, _pool.Rent(100).Segment.Array);
        Assert.Equal(0, _pool.IdleCount);
    }

    [Fact]
    public void Releasing_more_than_retained_throws_and_returns_nothing_more()
    {
        var buffer = _pool.Rent(100);
        buffer.Release();

        Assert.Throws<InvalidOperationException>(buffer.Release);
        Assert.Equal(1, _pool.IdleCount);
    }

    [Fact]
    public void Only_the_last_of_several_references_returns_the_array()
    {
        var buffer = _pool.Rent(100);
        buffer.Retain();
        buffer.Retain();

        buffer.Release();
        buffer.Release();
        Assert.Equal(0, _pool.IdleCount);

        buffer.Release();
        Assert.Equal(1, _pool.IdleCount);
    }

    [Fact]
    public void A_buffer_without_a_pool_can_be_released() =>
        Assert.Null(Record.Exception(new PooledBuffer<float>(new float[4]).Release));
}
