using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Tests.Loading;

namespace Sholto.App.Audio.Tests.Pooling;

public class PooledAnalysisRunTests
{
    [Fact]
    public void A_run_holds_the_samples_until_it_ends()
    {
        const string path = "/a.wav";
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var rig = new TrackAnalysisRunRig();
        var buffer = pool.Rent(8);

        rig.Run.KickOffAnalysis(path, new AudioSamples(buffer, 48000, 2));
        buffer.Release();
        Assert.Equal(0, pool.IdleCount);

        rig.Pipeline.CompleteAll(path, bpm: 120);
        Assert.True(SpinWait.SpinUntil(() => pool.IdleCount == 1, TimeSpan.FromSeconds(30)), $"idle {pool.IdleCount}");
    }
}
