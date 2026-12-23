using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Data.Health;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>The startup sequence on its own, with no window and no Avalonia: which questions the App asks
/// and when, what it persists, and what it does when the library database is there or is not. The numbered
/// properties are the ones the old App.InitializeServices kept (P1-P8, task C38).</summary>
public class AppLifecycleTests
{
    private static string NewMusicDir() => Directory.CreateTempSubdirectory("sholto-music-").FullName;

    /// <summary>The sequence runs on the thread pool, so a test waits for its effect.</summary>
    private static async Task Eventually(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The condition never became true.");
            await Task.Delay(10);
        }
    }

    // ---- Tool check -----------------------------------------------------------------------------

    [Fact]
    public async Task Starting_announces_the_boot_time_tool_check()
    {
        var check = new SystemCheck([new ToolPresence("beat-model", ToolCapabilities.Beats, true, null)]);
        var rig = new AppLifecycleRig(systemCheck: check);
        var reported = new RecordingHandler<SystemCheckReported>();
        rig.Library.Bus.Subscribe(reported);

        await rig.OnAppThreadAsync(rig.Lifecycle.Start);

        var announced = Assert.Single(reported.Received);
        Assert.Equal(SystemHealth.Offline, announced.Health);
        Assert.Equal(check.ToReported().Tools, announced.Tools);
    }

    // ---- Database services ----------------------------------------------------------------------

    [Fact]
    public async Task With_the_database_the_tag_and_crate_services_markers_and_multiplier_store_are_attached()
    {
        var rig = new AppLifecycleRig(musicDirOverride: NewMusicDir());
        var attached = 0;
        rig.Library.Library.ServicesAttached += (_, _) => attached++;

        rig.Lifecycle.Start();
        await Eventually(() => rig.Library.Library.Rows.Count == 3);

        Assert.Equal(1, attached);
        var alpha = LibrarySessionRig.Alpha;
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.LoadTrack(alpha, alpha.FilePath, [], bpmMultiplier: 1.0));
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.HalveBpm());
        Assert.Equal(new[] { (alpha.FilePath, 0.5) }, rig.Library.Multipliers.Puts);
        // MEMORY works once the deck's saved points were read; a save on a point already saved is refused.
        await Eventually(() =>
        {
            rig.OnAppThreadAsync(() => rig.DeckMemory.Save(0)).GetAwaiter().GetResult();
            return rig.MemoryPoints.Calls.Count == 1;
        });
        Assert.Equal(["add 0"], rig.MemoryPoints.Calls);
        Assert.Same(rig.Stack!.MarkerGrid, rig.GridFollower.Attached);   // saved positions follow grid adjustments
        Assert.Same(rig.Stack!.LibraryImports, rig.RekordboxImport.Attached);   // a rekordbox import can write
        var stores = rig.SetListStores.Current!;   // set lists can read and write
        Assert.Same(rig.Stack!.SetLists, stores.Sets);
        Assert.Same(rig.Stack!.VocalDetections, stores.Vocals);
        Assert.Same(rig.Stack!.VocalRegionEdits, stores.VocalEdits);
        Assert.Same(rig.Stack!.GridAdjustments, stores.Grids);
        Assert.Same(rig.Stack!.BasicAnalyses, stores.Analyses);
    }

    [Fact]
    public async Task With_set_lists_off_the_database_still_attaches_the_rest()
    {
        var rig = new AppLifecycleRig(musicDirOverride: NewMusicDir(), setLists: false);

        rig.Lifecycle.Start();
        await rig.Database.Opened;

        Assert.Same(rig.Stack!.MarkerGrid, rig.GridFollower.Attached);
        Assert.Null(rig.SetListStores.Current);
    }

    [Fact]
    public async Task With_the_rekordbox_import_off_the_database_still_attaches_the_rest()
    {
        var rig = new AppLifecycleRig(musicDirOverride: NewMusicDir(), rekordboxImport: false);

        rig.Lifecycle.Start();
        await rig.Database.Opened;

        Assert.Same(rig.Stack!.MarkerGrid, rig.GridFollower.Attached);
        Assert.Null(rig.RekordboxImport.Attached);
    }

    [Fact]
    public async Task Without_the_database_none_of_that_is_attached()
    {
        var rig = new AppLifecycleRig(databaseAvailable: false, musicDirOverride: NewMusicDir());
        var attached = 0;
        rig.Library.Library.ServicesAttached += (_, _) => attached++;

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await Eventually(() => rig.Library.Library.Rows.Count == 3);

        Assert.Equal(0, attached);
        var alpha = LibrarySessionRig.Alpha;
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.LoadTrack(alpha, alpha.FilePath, [], bpmMultiplier: 1.0));
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.HalveBpm());
        Assert.Empty(rig.Library.Multipliers.Puts);
        Assert.Equal(0.5, rig.Library.Library.GetBpmMultiplierFor(alpha.FilePath));
        await rig.OnAppThreadAsync(() => rig.DeckMemory.Save(0));
        Assert.Empty(rig.DeckMemory.PointsOf(0));
        Assert.Empty(rig.MemoryPoints.Calls);
        Assert.Null(rig.GridFollower.Attached);
        Assert.Null(rig.RekordboxImport.Attached);
        Assert.Null(rig.SetListStores.Current);
    }

    [Fact]
    public void Stopping_stops_the_audio_engine()
    {
        var rig = new AppLifecycleRig();

        rig.Lifecycle.Stop();

        Assert.True(rig.Audio.Stopped);
    }
}
