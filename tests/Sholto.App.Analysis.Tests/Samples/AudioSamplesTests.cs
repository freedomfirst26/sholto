using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis.Tests.Samples;

public class AudioSamplesTests
{
    [Theory]
    [InlineData(1, 12)]
    [InlineData(2, 6)]
    public void Frames_count_the_valid_samples_per_channel(int channels, int frames)
    {
        var buffer = new PooledBuffer<float>(new float[20], 12, pool: null);

        Assert.Equal(frames, new AudioSamples(buffer, 48000, channels).Frames);
    }
}
