using Sholto.Data.RekordboxImport;

namespace Sholto.Data.Tests;

public class RekordboxImportChangedTests
{
    [Fact]
    public void Slot_is_zero()
    {
        var e = new RekordboxImportChanged(RekordboxImportPhase.Writing, 3, 10, null, null);

        Assert.Equal(0, e.Slot);
    }

    [Fact]
    public void A_finished_value_with_a_report_equals_the_same_value()
    {
        var report = new RekordboxImportReport(
            SongsInFile: 4, SongsMatched: 3, NotFound: ["C:/Music/Made Up Song.mp3"],
            HotCuesAdded: 5, MemoryCuesAdded: 2, SavedLoopsAdded: 1, CuePointsSet: 3,
            GridsImported: 2, GridsSkipped: 1, RatingsSet: 3,
            CratesCreated: 2, CratesUpdated: 1, CrateSongsAdded: 6);

        var a = new RekordboxImportChanged(RekordboxImportPhase.Finished, 3, 3, report, null);
        var b = new RekordboxImportChanged(RekordboxImportPhase.Finished, 3, 3, report, null);

        Assert.Equal(a, b);
    }

    [Fact]
    public void The_idle_default_has_no_report_and_no_error()
    {
        var e = default(RekordboxImportChanged);

        Assert.Equal(RekordboxImportPhase.Idle, e.Phase);
        Assert.Null(e.Report);
        Assert.Null(e.Error);
    }
}
