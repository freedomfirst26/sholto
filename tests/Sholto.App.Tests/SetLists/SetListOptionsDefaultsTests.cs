using Sholto.App.SetLists;
using Xunit;

namespace Sholto.App.Tests.SetLists;

public class SetListOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new SetListOptions();

        Assert.Equal(100, o.MaxSongs);
        Assert.Equal(100, o.MaxNameLength);
        Assert.Equal(200, o.MaxNoteLength);
        Assert.Equal(1, o.MinLengthBars);
        Assert.Equal(64, o.MaxLengthBars);
        Assert.Equal(6, o.MaxTempoChangePercent);
        Assert.Equal(0.26, o.JoinMovedToleranceBars);
        Assert.Equal(0.005, o.BpmChangedFraction);
        Assert.Equal(200, o.ProfileCacheSize);
        Assert.Equal(4, o.ProfileParallelism);
        Assert.Equal(16, o.ArmBars);
        Assert.Equal(5, o.LoadAfterStoppedSec);
        Assert.Equal(16, o.SettleBars);
    }
}
