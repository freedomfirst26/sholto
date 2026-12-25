using Sholto.Interface.Bench.Soak;

namespace Sholto.Interface.Bench.Tests.Soak;

public sealed class SoakOptionsDefaultsTests
{
    [Fact]
    public void Defaults_ArePinned()
    {
        var options = new SoakOptions();

        Assert.Equal(128, options.FramesPerBlock);
        Assert.Equal(4, options.Channels);
        Assert.Equal(TimeSpan.FromMinutes(10), options.Duration);
        Assert.Equal(TimeSpan.FromMinutes(1), options.ReportInterval);
        Assert.Equal(TimeSpan.FromMilliseconds(10), options.ControlTick);
        Assert.Equal(TimeSpan.FromMilliseconds(100), options.PressInterval);
        Assert.Equal(TimeSpan.FromSeconds(5), options.LoadInterval);
        Assert.Equal(60, options.TrackSeconds);
        Assert.Equal(1, options.Seed);
        Assert.Equal(150 * 1024 * 1024, options.StandingBytes);
        Assert.Equal(1024, options.ObjectBytes);
        Assert.Equal(1024 * 1024, options.GarbageBytesPerStep);
        Assert.Equal(TimeSpan.FromMilliseconds(10), options.GarbageStep);
        Assert.Equal(10 * 1024 * 1024, options.LastingBytes);
        Assert.Equal(TimeSpan.FromSeconds(3), options.LastingInterval);
        Assert.Equal(20, options.LastingBatchesKept);
        Assert.Equal(300, options.TrackArraySeconds);
        Assert.Equal(TimeSpan.FromSeconds(3), options.TrackArrayInterval);
        Assert.Equal(2, options.TrackArraysKept);
        Assert.Equal(2.0, options.GapLimitRatio);
    }
}
