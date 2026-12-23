using Sholto.App.Browsing.Rekordbox;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>The rekordbox import options keep their documented defaults.</summary>
public class RekordboxImportOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new RekordboxImportOptions();

        Assert.Equal(2.0, options.DurationToleranceSec);
        Assert.Equal(0.05, options.ConstantTempoToleranceBpm);
        Assert.Equal(0.001, options.SamePointToleranceSec);
        Assert.Equal(200, options.BatchSize);
        Assert.Equal(["CD", "Disc", "Disk"], options.DiscFolderWords);
    }
}
