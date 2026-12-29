using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stores;
using Sholto.App.SetLists;
using Sholto.App.Tests.Segments;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.VocalClash;
using Xunit;

namespace Sholto.App.Tests.SetLists;

public sealed class SongProfileReaderTests
{
    private const double Bpm = 126.37;
    private const double FirstDownbeat = 0.43;

    /// <summary>112 bars whose first downbeat is not at 0, so a lost offset shows.</summary>
    private BasicAnalysis Analysis(double firstDownbeat = FirstDownbeat)
    {
        var track = new SyntheticTrackBuilder(Bpm).AddStandardStructure().Build();
        var (beats, downbeats) = track.Grid.ShiftedBy(firstDownbeat).Materialise();
        return track.Analysis with { BeatTimes = beats, DownbeatTimes = downbeats, LoudnessLufs = -8.5 };
    }

    private async Task<SongProfile> ReadAsync(SongRig rig, int number = 1) =>
        Assert.Single(await rig.Profiles.ReadAsync([rig.Song(number).TrackId]));

    public static TheoryData<string, double?, double?, double?, double?> Grids => new()
    {
        { "no adjustment", null, null, null, null },
        { "saved offset", null, 0.137, null, null },
        { "saved offset back past the start", null, -0.6, null, null },
        { "offset of more than a bar", null, 4.2, null, null },
        { "BPM override", 128.11, 0.0, null, null },
        { "BPM override and offset", 63.2, 0.25, null, null },
        { "imported grid", null, null, 126.5, 1.234 },
        { "imported grid at the detected tempo", null, null, Bpm, 0.9 },
        { "saved correction wins over the import", null, 0.02, 126.5, 1.234 },
        { "correction that leaves no grid", 0.0, 0.1, null, null },
    };

    /// <summary>The test that matters: a join is saved in these bars and played in the deck's.</summary>
    [Theory]
    [MemberData(nameof(Grids))]
    public async Task The_bars_and_sections_are_the_ones_a_real_deck_publishes(
        string _, double? savedBpm, double? savedOffset, double? importedBpm, double? importedDownbeat)
    {
        using var rig = new SongRig();
        var stored = Analysis();
        rig.Analyses.ByPath[rig.Song().FilePath] = stored;
        var deckGrids = new StoredGrids();
        foreach (var grids in new[] { rig.Grids, deckGrids })
        {
            grids.Saved = savedOffset is { } offset ? new SavedGridAdjustment(savedBpm, offset) : null;
            grids.Imported = importedBpm is { } bpm ? new ImportedGrid(bpm, importedDownbeat!.Value) : null;
        }

        var deck = await new SectionsOnADeck().LoadAsync(rig.Song().FilePath, stored, deckGrids);
        var profile = await ReadAsync(rig);

        Assert.Equal(SongProfileState.Ready, profile.State);
        Assert.NotEmpty(deck.Sections);
        Assert.Equal(deck.FirstDownbeatSec, profile.FirstDownbeatSec);
        Assert.Equal(deck.BarPeriodSec, profile.BarPeriodSec);
        Assert.Equal(deck.TotalBars, profile.TotalBars);
        Assert.Equal(deck.PhraseGrid, profile.PhraseGrid);
        Assert.Equal(deck.Sections.Select(s => (s.Kind, s.StartBar, s.Bars)), profile.Sections.Select(s => (s.Kind, s.StartBar, s.Bars)));
        Assert.Equal(0, rig.Grids.Writes);
    }

    [Fact]
    public async Task A_correction_really_moves_the_bars()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        rig.Grids.Saved = new SavedGridAdjustment(120.0, 0.1);

        var profile = await ReadAsync(rig);

        Assert.Equal(120.0, profile.Bpm);
        Assert.Equal(2.0, profile.BarPeriodSec, 9);
        Assert.Equal(FirstDownbeat + 0.1, profile.FirstDownbeatSec, 9);
    }

    [Fact]
    public async Task A_ready_song_carries_its_library_facts()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        rig.Change(song => song with { MusicalKey = new KeyRef(9, false) });

        var profile = await ReadAsync(rig);

        Assert.Equal(rig.Song().TrackId, profile.TrackId);
        Assert.Equal(rig.Song().FilePath, profile.FilePath);
        Assert.Equal(("Song 1", "Artist 1"), (profile.Title, profile.Artist));
        Assert.Equal(new KeyRef(9, false), profile.Key);
        Assert.Equal(-8.5, profile.LoudnessLufs);
        Assert.Equal(Bpm, profile.Bpm, 9);
    }

    [Fact]
    public async Task Profiles_come_in_the_order_asked_repeats_and_unknown_ids_included()
    {
        using var rig = new SongRig(songs: 2);
        rig.Analyses.ByPath[rig.Song(1).FilePath] = Analysis();
        Guid one = rig.Song(1).TrackId, two = rig.Song(2).TrackId, stranger = Guid.NewGuid();

        var profiles = await rig.Profiles.ReadAsync([two, stranger, one, Guid.Empty, two]);

        Assert.Equal([two, stranger, one, Guid.Empty, two], profiles.Select(p => p.TrackId));
        Assert.Equal(
            [SongProfileState.NeedsAnalysis, SongProfileState.Unknown, SongProfileState.Ready, SongProfileState.Unknown, SongProfileState.NeedsAnalysis],
            profiles.Select(p => p.State));
    }

    [Fact]
    public async Task A_song_with_no_stored_analysis_says_why()
    {
        using var rig = new SongRig();
        Assert.Equal(SongProfileState.NeedsAnalysis, (await ReadAsync(rig)).State);

        rig.Change(song => song with { HasRequiredFailure = true });
        Assert.Equal(SongProfileState.Failed, (await ReadAsync(rig)).State);

        rig.Change(song => song with { IsAnalyzing = true });
        var analysing = await ReadAsync(rig);
        Assert.Equal(SongProfileState.Analyzing, analysing.State);
        Assert.Equal("Song 1", analysing.Title);
    }

    [Fact]
    public async Task A_song_whose_stems_are_still_being_made_is_ready()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        rig.Change(song => song with { IsAnalyzing = true });

        Assert.Equal(SongProfileState.Ready, (await ReadAsync(rig)).State);
    }

    [Fact]
    public async Task A_file_that_is_gone_is_missing_whatever_is_stored()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        File.Delete(rig.Song().FilePath);

        var profile = await ReadAsync(rig);

        Assert.Equal(SongProfileState.FileMissing, profile.State);
        Assert.Equal("Song 1", profile.Title);
    }

    [Fact]
    public async Task An_analysis_that_found_no_beat_has_failed()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis() with { Bpm = 0, BeatTimes = [], DownbeatTimes = [] };

        var profile = await ReadAsync(rig);

        Assert.Equal(SongProfileState.Failed, profile.State);
        Assert.Equal(0, profile.TotalBars);
    }

    [Fact]
    public async Task Before_the_database_opens_a_song_needs_analysis()
    {
        using var rig = new SongRig(databaseOpen: false);

        Assert.Equal(SongProfileState.NeedsAnalysis, (await ReadAsync(rig)).State);
    }

    [Fact]
    public async Task A_read_that_throws_fails_that_song_and_is_logged()
    {
        using var rig = new SongRig();
        rig.Analyses.Fails = new InvalidOperationException("disk on fire");

        Assert.Equal(SongProfileState.Failed, (await ReadAsync(rig)).State);
        Assert.Contains(rig.Logs.Lines, line => line.Message.Contains("disk on fire"));
    }

    [Fact]
    public async Task Vocals_are_unknown_none_or_whole_bars_with_the_djs_edits()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        Assert.Null((await ReadAsync(rig)).VocalBars);

        rig.Vocals.Detected = [];
        Assert.Empty((await ReadAsync(rig)).VocalBars!);

        double bar = 240 / Bpm;
        rig.Vocals.Detected = [new VocalRegion(FirstDownbeat + 8 * bar, FirstDownbeat + 16 * bar), new VocalRegion(FirstDownbeat + 40 * bar, FirstDownbeat + 44 * bar)];
        rig.Vocals.Edits = [new VocalRegionChange(FirstDownbeat + 39 * bar, FirstDownbeat + 45 * bar, VocalRegionEditKind.Erase)];
        Assert.Equal([new BarSpan(8, 8)], (await ReadAsync(rig)).VocalBars!);

        // As many edits as before, but another one.
        rig.Vocals.Edits = [new VocalRegionChange(FirstDownbeat + 7 * bar, FirstDownbeat + 17 * bar, VocalRegionEditKind.Erase)];
        Assert.Equal([new BarSpan(40, 4)], (await ReadAsync(rig)).VocalBars!);
    }

    [Fact]
    public async Task An_unchanged_song_is_read_from_the_database_once()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();

        var first = await ReadAsync(rig);
        var second = await ReadAsync(rig);

        Assert.Same(first, second);
        Assert.Single(rig.Analyses.Reads);
    }

    [Fact]
    public async Task A_moved_grid_a_new_file_and_a_finished_analysis_are_each_read_again()
    {
        using var rig = new SongRig();
        var path = rig.Song().FilePath;
        rig.Analyses.ByPath[path] = Analysis();
        await ReadAsync(rig);

        rig.Grids.Saved = new SavedGridAdjustment(null, 0.05);
        Assert.Equal(FirstDownbeat + 0.05, (await ReadAsync(rig)).FirstDownbeatSec, 9);
        Assert.Equal(2, rig.Analyses.Reads.Count);

        File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddMinutes(1));
        await ReadAsync(rig);
        Assert.Equal(3, rig.Analyses.Reads.Count);

        // Same file, same tempo, another downbeat: only the replaced library row gives the re-analysis away.
        rig.Analyses.ByPath[path] = Analysis(firstDownbeat: 0.9);
        rig.Change(song => song with { });
        Assert.Equal(0.95, (await ReadAsync(rig)).FirstDownbeatSec, 9);
        Assert.Equal(4, rig.Analyses.Reads.Count);
    }

    [Fact]
    public async Task A_grid_moved_while_it_was_read_is_not_kept_under_the_old_grid()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        rig.Analyses.DuringRead = () => rig.Grids.Saved = new SavedGridAdjustment(null, 0.2);
        await ReadAsync(rig);
        rig.Analyses.DuringRead = null;

        rig.Grids.Saved = null;

        Assert.Equal(FirstDownbeat, (await ReadAsync(rig)).FirstDownbeatSec, 9);
    }

    [Fact]
    public async Task Only_the_last_profiles_are_kept()
    {
        using var rig = new SongRig(songs: 3, new SetListOptions { ProfileCacheSize = 2 });
        for (int n = 1; n <= 3; n++) rig.Analyses.ByPath[rig.Song(n).FilePath] = Analysis();
        await ReadAsync(rig, 1);
        await ReadAsync(rig, 2);
        await ReadAsync(rig, 1);   // used again, so 2 is now the oldest
        await ReadAsync(rig, 3);
        rig.Analyses.Reads.Clear();

        await ReadAsync(rig, 1);
        await ReadAsync(rig, 3);
        Assert.Empty(rig.Analyses.Reads);
        await ReadAsync(rig, 2);
        Assert.Single(rig.Analyses.Reads);
    }

    [Fact]
    public async Task At_most_the_set_number_of_songs_are_read_at_once()
    {
        using var rig = new SongRig(songs: 8, new SetListOptions { ProfileParallelism = 2 });
        rig.Analyses.Takes = TimeSpan.FromMilliseconds(20);

        await rig.Profiles.ReadAsync([.. Enumerable.Range(1, 8).Select(n => rig.Song(n).TrackId)]);

        Assert.Equal(8, rig.Analyses.Reads.Count);
        Assert.InRange(rig.Analyses.MostAtOnce, 1, 2);
    }

    [Fact]
    public async Task Reading_writes_to_no_store()
    {
        using var rig = new SongRig();
        rig.Analyses.ByPath[rig.Song().FilePath] = Analysis();
        rig.Grids.Imported = new ImportedGrid(125, 1.0);   // a deck saves this one as the song's correction
        rig.Vocals.Detected = [new VocalRegion(1, 9)];

        await ReadAsync(rig);
        await rig.Overviews.ReadAsync(rig.Song().TrackId, 100);

        Assert.Equal((0, 0, 0), (rig.Analyses.Writes, rig.Grids.Writes, rig.Vocals.Writes));
    }
}
