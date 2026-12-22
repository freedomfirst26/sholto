using Sholto.App.Browsing;
using Sholto.Data.RekordboxImport;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>The rekordbox import handler end to end over made-up songs: what it publishes, what it writes, what it
/// refuses.</summary>
public class RekordboxImportTests
{
    // Made-up songs: a.mp3 and b.mp3 are in the library (under another drive), zz.mp3 is not.
    private const string Collection = """
        <?xml version="1.0" encoding="UTF-8"?>
        <DJ_PLAYLISTS Version="1.0.0">
          <PRODUCT Name="rekordbox" Version="6.8.5" Company="AlphaTheta"/>
          <COLLECTION Entries="3">
            <TRACK TrackID="1" Name="Alpha" Artist="Zed" TotalTime="180" Rating="204"
                   Location="file://localhost/C:/Users/dj/Music/a.mp3">
              <TEMPO Inizio="0.5" Bpm="120.00" Metro="4/4" Battito="1"/>
              <POSITION_MARK Name="" Type="0" Start="1.000" Num="0" Red="40" Green="226" Blue="20"/>
              <POSITION_MARK Name="Break" Type="0" Start="30.000" Num="-1"/>
              <POSITION_MARK Name="Vox" Type="4" Start="40.000" End="44.000" Num="-1"/>
              <POSITION_MARK Name="" Type="3" Start="0.500" Num="-1"/>
            </TRACK>
            <TRACK TrackID="2" Name="Bravo" Artist="Abe" TotalTime="240" Rating="255"
                   Location="file://localhost/C:/Users/dj/Music/b.mp3">
              <TEMPO Inizio="0.0" Bpm="128.00" Metro="4/4" Battito="1"/>
              <TEMPO Inizio="60.0" Bpm="131.00" Metro="4/4" Battito="1"/>
            </TRACK>
            <TRACK TrackID="3" Name="Gone" Artist="Nobody" TotalTime="200" Rating="0"
                   Location="file://localhost/C:/Users/dj/Music/zz.mp3"/>
          </COLLECTION>
          <PLAYLISTS>
            <NODE Type="0" Name="ROOT" Count="1">
              <NODE Type="0" Name="Techno" Count="1">
                <NODE Name="Peak" Type="1" KeyType="0" Entries="3">
                  <TRACK Key="2"/>
                  <TRACK Key="3"/>
                  <TRACK Key="1"/>
                </NODE>
              </NODE>
            </NODE>
          </PLAYLISTS>
        </DJ_PLAYLISTS>
        """;

    [Fact]
    public async Task The_happy_path_reports_reading_matching_writing_and_finished_with_the_right_counts()
    {
        var rig = new RekordboxImportRig(batchSize: 1);
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);

        var end = await rig.RunAsync(Collection);

        Assert.Equal(RekordboxImportPhase.Finished, end.Phase);
        Assert.Equal(
            [
                (RekordboxImportPhase.Reading, 0, 0), (RekordboxImportPhase.Matching, 0, 0),
                (RekordboxImportPhase.Writing, 0, 2), (RekordboxImportPhase.Writing, 1, 2), (RekordboxImportPhase.Writing, 2, 2),
                (RekordboxImportPhase.Finished, 0, 0),
            ],
            rig.Events.Received.Select(e => (e.Phase, e.Done, e.Total)).ToArray());
        var report = end.Report!.Value;
        Assert.Equal(3, report.SongsInFile);
        Assert.Equal(2, report.SongsMatched);
        Assert.Equal(["C:/Users/dj/Music/zz.mp3"], report.NotFound);
        Assert.Equal(1, report.HotCuesAdded);
        Assert.Equal(1, report.MemoryCuesAdded);
        Assert.Equal(1, report.SavedLoopsAdded);
        Assert.Equal(1, report.CuePointsSet);
        Assert.Equal(1, report.GridsImported);
        Assert.Equal(1, report.GridsSkipped);
        Assert.Equal(2, report.RatingsSet);
        Assert.Equal(1, report.CratesCreated);
        Assert.Equal(2, report.CrateSongsAdded);
        Assert.Null(end.Error);

        Assert.Equal(2, rig.Store.TrackBatches.Count);
        Assert.Equal(rig.IdOf(LibrarySessionRig.Alpha), rig.Store.TrackBatches[0].Single().TrackId);
        var crate = rig.Store.Crates.Single();
        Assert.Equal("Techno / Peak", crate.Name);
        Assert.Equal([rig.IdOf(LibrarySessionRig.Bravo), rig.IdOf(LibrarySessionRig.Alpha)], crate.TrackIds);
        Assert.Equal(1, rig.Membership.Invalidations);
    }

    [Fact]
    public async Task A_rating_of_204_gives_four_stars_only_to_a_song_rated_zero()
    {
        var rig = new RekordboxImportRig();
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);
        rig.Library.Library.SetRating(LibrarySessionRig.Bravo.FilePath, 2);   // the DJ rated Bravo in Sholto

        var end = await rig.RunAsync(Collection);

        Assert.Equal(4, rig.Library.Library.SummaryFor(LibrarySessionRig.Alpha.FilePath)!.Rating);
        Assert.Equal(2, rig.Library.Library.SummaryFor(LibrarySessionRig.Bravo.FilePath)!.Rating);
        Assert.Equal(1, end.Report!.Value.RatingsSet);
    }

    [Fact]
    public async Task A_file_that_is_not_a_rekordbox_collection_fails_with_its_message()
    {
        var rig = new RekordboxImportRig();
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);

        var end = await rig.RunAsync("<playlist><song/></playlist>");

        Assert.Equal(RekordboxImportPhase.Failed, end.Phase);
        Assert.Contains("not a rekordbox collection", end.Error);
        Assert.Empty(rig.Store.TrackBatches);
    }

    [Fact]
    public async Task A_missing_file_fails()
    {
        var rig = new RekordboxImportRig();
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);

        rig.Send("/nowhere/sholto-missing-collection.xml");
        var end = await rig.Ended.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(RekordboxImportPhase.Failed, end.Phase);
        Assert.False(string.IsNullOrEmpty(end.Error));
    }

    [Fact]
    public async Task With_no_database_it_refuses()
    {
        var rig = new RekordboxImportRig();
        await rig.ScanAsync();

        var end = await rig.RunAsync(Collection);

        Assert.Equal(new RekordboxImportChanged(RekordboxImportPhase.Failed, 0, 0, null, "The library database is not open."), end);
    }

    [Fact]
    public async Task With_an_empty_library_it_asks_for_the_music_folder()
    {
        var rig = new RekordboxImportRig();
        rig.Import.Attach(rig.Store);

        var end = await rig.RunAsync(Collection);

        Assert.Equal("Set your music folder first (Settings ▸ Folders…).", end.Error);
    }

    [Fact]
    public async Task While_the_music_folder_scan_runs_it_refuses()
    {
        var rig = new RekordboxImportRig();
        rig.Import.Attach(rig.Store);
        var catalog = new GatedTrackCatalog(rig.Library.Catalog);
        var scan = rig.Library.Library.ScanAsync("/music",
            new LibraryStack(catalog, new FakeTagService(new Dictionary<Guid, IReadOnlyList<string>>()),
                new FakeBasicAnalysisStore(new Dictionary<string, double>()), rig.Library.Multipliers));
        Assert.True(rig.Library.Library.IsScanning);

        var end = await rig.RunAsync(Collection);
        catalog.Release();
        await scan;

        Assert.Equal(RekordboxImportPhase.Failed, end.Phase);
        Assert.Equal("Wait for the music folder scan to finish, then import again.", end.Error);
    }

    [Fact]
    public async Task A_second_command_while_one_runs_is_ignored()
    {
        var rig = new RekordboxImportRig(gatedStore: true);
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);
        var path = rig.Write(Collection);

        rig.Send(path);
        await rig.Store.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        rig.Send(path);
        rig.Store.Release();
        var end = await rig.Ended.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(RekordboxImportPhase.Finished, end.Phase);
        Assert.Single(rig.Events.Received, e => e.Phase == RekordboxImportPhase.Reading);
        Assert.Contains(rig.Logs.Lines, l => l.Message.Contains("already running"));
    }

    [Fact]
    public async Task A_deck_holding_an_imported_song_reloads_its_memory_hot_cues_and_cue_point_in_that_order()
    {
        var rig = new RekordboxImportRig();
        await rig.ScanAsync();
        rig.Import.Attach(rig.Store);
        var alpha = LibrarySessionRig.Alpha;
        var charlie = LibrarySessionRig.Charlie;
        rig.Library.Deck1.LoadTrack(charlie, charlie.FilePath, [], bpmMultiplier: 1.0);   // not in the file
        rig.Library.Deck2.LoadTrack(alpha, alpha.FilePath, [], bpmMultiplier: 1.0);

        await rig.RunAsync(Collection);

        Assert.Equal(["memory 1", "hot cues 1", "cue point 1"], rig.Reloads);
    }

    [Fact]
    public async Task Imported_ratings_are_saved_in_one_write_off_the_app_thread()
    {
        var appThread = new InlineAppThread();
        var rig = new RekordboxImportRig(appThread: appThread);
        var catalog = new RatingWritesCatalog(rig.Library.Catalog, appThread);
        await rig.Library.Library.ScanAsync("/music",
            new LibraryStack(catalog, new FakeTagService(new Dictionary<Guid, IReadOnlyList<string>>()),
                new FakeBasicAnalysisStore(new Dictionary<string, double>()), rig.Library.Multipliers));
        rig.Import.Attach(rig.Store);

        var end = await rig.RunAsync(Collection);

        Assert.Equal(2, end.Report!.Value.RatingsSet);
        Assert.Equal((Writes: 1, OnAppThread: 0), (catalog.Writes, catalog.WritesOnAppThread));
        Assert.Equal([(rig.IdOf(LibrarySessionRig.Alpha), 4), (rig.IdOf(LibrarySessionRig.Bravo), 5)], catalog.Ratings);
    }
}
