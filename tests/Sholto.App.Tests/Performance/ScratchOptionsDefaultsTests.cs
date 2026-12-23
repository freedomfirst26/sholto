using Sholto.App.Decks;
using Xunit;

namespace Sholto.App.Tests.Performance;

/// <summary>Pins the platter-feel defaults.</summary>
public class ScratchOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new ScratchOptions();

        Assert.Equal(0.05, o.TopPlatterSecsPerTick);
        Assert.Equal(1.0, o.ShiftSeekMultiplier);
        Assert.Equal(0.00125, o.SideRingSecsPerTick);
        Assert.Equal(2048, o.PlatterTicksPerRevolution);
        Assert.Equal(1.8, o.VinylRevolutionSeconds, 12);
        Assert.Equal(80, o.ReleaseIdleMs);
        Assert.Equal(0.02, o.SmoothingTauSec);
        Assert.Equal(0.03, o.VelocityWindowSec);
        Assert.Equal(2.0, o.VelocityOverdueIntervals);
        Assert.Equal(0.02, o.VelocityOverdueMinSec);
        Assert.True(o.FollowPlatterAfterRelease);
        Assert.Equal(0.10, o.FollowForwardBand);
        Assert.Equal(0.05, o.FollowStopSpeed);
        Assert.Equal(0.04, o.FollowSettleSec);
        Assert.Equal(120.0, o.FallbackBpm);
        Assert.Equal(2.0, o.CoastKnee);
        Assert.Equal(0.175, o.CoastTailTauSec);
        Assert.False(o.Log);
        Assert.Equal(TimeSpan.FromMilliseconds(250), o.ActiveJogWindow);
        Assert.Equal(0.45, o.BrakeSeconds);
    }
}
