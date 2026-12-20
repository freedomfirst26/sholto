using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Analysis.Tests.Stems;

public class StemSamplesTests
{
    [Fact]
    public void Plain_arrays_run_to_the_shortest_stem() =>
        Assert.Equal(4, new StemSamples(new float[6], new float[4], new float[8], new float[6]).Length);

    [Fact]
    public void Pooled_stems_run_to_the_shortest_valid_length_and_release_once()
    {
        var pool = new SampleBufferPool(Options.Create(new SampleBufferPoolOptions()));
        var stems = new StemSamples(pool.Rent(10), pool.Rent(8), pool.Rent(10), pool.Rent(10));

        Assert.Equal(8, stems.Length);
        stems.Release();
        stems.Release();
        Assert.Equal(4, pool.IdleCount);
    }
}
