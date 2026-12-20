using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis.Tests.Samples;

public class SampleBufferTests
{
    [Fact]
    public void An_exact_array_is_its_own_exact_copy()
    {
        var samples = new float[] { 1, 2, 3 };
        Assert.Same(samples, new SampleBuffer(samples).ToExactArray());
    }

    [Fact]
    public void A_longer_array_is_trimmed_to_its_length_in_a_copy()
    {
        var buffer = new SampleBuffer([1, 2, 3, 99], 3, pool: null);

        Assert.Equal([1f, 2f, 3f], buffer.ToExactArray());
        Assert.Equal(3, buffer.Span.Length);
        Assert.Equal(3, buffer.Memory.Length);
    }

    [Fact]
    public void Releasing_more_than_retained_throws()
    {
        var buffer = new SampleBuffer(new float[4]);
        buffer.Release();
        Assert.Throws<InvalidOperationException>(buffer.Release);
    }

    [Fact]
    public void The_length_cannot_exceed_the_array()
    {
        var buffer = new SampleBuffer(new float[4]);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.SetLength(5));
        buffer.SetLength(2);
        Assert.Equal(2, buffer.Length);
    }
}
