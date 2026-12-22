using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis.Tests;

public class DecodedTrackTests
{
    [Fact]
    public void An_exact_array_is_used_as_it_is()
    {
        var samples = new float[] { 1, 2 };

        Assert.Same(samples, new DecodedTrack("a.wav", samples, 48000, 2).StereoSamples);
    }

    [Fact]
    public void A_longer_buffer_is_trimmed_once()
    {
        var buffer = new PooledBuffer<float>([1, 2, 99, 99], 2, pool: null);
        var track = new DecodedTrack("a.wav", new AudioSamples(buffer, 48000, 2));

        Assert.Equal([1f, 2f], track.StereoSamples);
        Assert.Same(track.StereoSamples, track.StereoSamples);
    }

    [Fact]
    public void Building_a_track_does_not_copy_its_samples()
    {
        const int length = 1_000_000;
        var audio = new AudioSamples(new PooledBuffer<float>(new float[length + 1], length, pool: null), 48000, 2);

        long before = GC.GetAllocatedBytesForCurrentThread();
        var track = new DecodedTrack("a.wav", audio);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(allocated < 100_000, $"building the track allocated {allocated} bytes");
        Assert.Equal(length, track.StereoSamples.Length);
    }
}
