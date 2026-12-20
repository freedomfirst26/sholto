using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Import;
using Sholto.App.Storage;
using Sholto.App.Storage.Entities;
using Sholto.Data;

namespace Sholto.App.Storage.Tests;

public class LibraryImportServiceTests : IAsyncLifetime
{
    private const double Tolerance = 0.001;
    private readonly TempSqliteDatabase _db = new();
    private IDbContextFactory<SholtoDbContext> _factory = null!;
    private LibraryImportService _service = null!;
    private Guid _a;
    private Guid _b;
    private Guid _c;

    public async Task InitializeAsync()
    {
        _factory = await new ContextCapturingStorage().OpenAsync(_db.Path);
        _service = new LibraryImportService(_factory);
        await using var db = _factory.CreateDbContext();
        var a = new Track { Path = "/music/a.flac", Title = "A", Artist = "X" };
        var b = new Track { Path = "/music/b.flac", Title = "B", Artist = "X" };
        var c = new Track { Path = "/music/c.flac", Title = "C", Artist = "X" };
        db.Tracks.AddRange(a, b, c);
        await db.SaveChangesAsync();
        (_a, _b, _c) = (a.Id, b.Id, c.Id);
    }

    public Task DisposeAsync()
    {
        _db.Dispose();
        return Task.CompletedTask;
    }

    private TrackImport Import(Guid id, IReadOnlyList<HotCue>? hot = null, IReadOnlyList<ImportedPoint>? points = null,
        double? cue = null, double? bpm = null, double? downbeat = null) =>
        new(id, hot ?? [], points ?? [], cue, bpm, downbeat);

    private async Task AddMarker(Marker marker)
    {
        await using var db = _factory.CreateDbContext();
        marker.CreatedAt = DateTime.UtcNow;
        db.Markers.Add(marker);
        await db.SaveChangesAsync();
    }

    private async Task<List<Marker>> Markers(Guid id, MarkerKind kind)
    {
        await using var db = _factory.CreateDbContext();
        return await db.Markers.Where(m => m.TrackId == id && m.Kind == kind).OrderBy(m => m.PositionSecs).ToListAsync();
    }

    [Fact]
    public async Task An_imported_hot_cue_keeps_its_name()
    {
        await _service.ApplyTracksAsync([Import(_a, hot: [new HotCue(0, 1, CueColour.Green, "Intro")])], Tolerance);

        Assert.Equal("Intro", (await Markers(_a, MarkerKind.Hot)).Single().Label);
    }

    [Fact]
    public async Task Hot_cues_fill_only_empty_pads()
    {
        await AddMarker(new Marker { TrackId = _a, Kind = MarkerKind.Hot, Slot = 2, PositionSecs = 50, Colour = (int)CueColour.Red });

        var outcome = await _service.ApplyTracksAsync([Import(_a, hot: [
            new HotCue(0, 1, CueColour.Green), new HotCue(2, 2, CueColour.Blue), new HotCue(3, 3, CueColour.Pink)])], Tolerance);

        Assert.Equal(2, outcome.HotCuesAdded);
        var hot = (await Markers(_a, MarkerKind.Hot)).OrderBy(m => m.Slot).ToList();
        Assert.Equal([(0, 1.0), (2, 50.0), (3, 3.0)], hot.Select(m => (m.Slot!.Value, m.PositionSecs)));
        Assert.Equal((int)CueColour.Green, hot[0].Colour);
    }

    [Fact]
    public async Task Two_cues_on_one_pad_in_one_import_keep_the_first()
    {
        var outcome = await _service.ApplyTracksAsync([Import(_a, hot: [
            new HotCue(4, 10, CueColour.Green), new HotCue(4, 20, CueColour.Blue)])], Tolerance);

        Assert.Equal(1, outcome.HotCuesAdded);
        Assert.Equal(10, Assert.Single(await Markers(_a, MarkerKind.Hot)).PositionSecs);
    }

    [Fact]
    public async Task A_memory_cue_within_the_tolerance_is_skipped_and_one_further_away_is_added()
    {
        await AddMarker(new Marker { TrackId = _a, Kind = MarkerKind.Memory, PositionSecs = 10 });

        var outcome = await _service.ApplyTracksAsync([Import(_a, points: [
            new ImportedPoint(10.0004, null, CueColour.Aqua, "near"),
            new ImportedPoint(10.005, null, CueColour.Aqua, "Drop")])], Tolerance);

        Assert.Equal(1, outcome.MemoryCuesAdded);
        var memory = await Markers(_a, MarkerKind.Memory);
        Assert.Equal([10, 10.005], memory.Select(m => m.PositionSecs));
        Assert.Equal("Drop", memory[1].Label);
        Assert.Equal((int)CueColour.Aqua, memory[1].Colour);
    }

    [Fact]
    public async Task A_loop_within_the_tolerance_at_both_ends_is_skipped_and_one_further_away_is_added()
    {
        await AddMarker(new Marker { TrackId = _a, Kind = MarkerKind.Loop, PositionSecs = 10, EndSecs = 14 });

        var outcome = await _service.ApplyTracksAsync([Import(_a, points: [
            new ImportedPoint(10.0004, 14.0004, CueColour.Orange, null),
            new ImportedPoint(10.0004, 14.005, CueColour.Orange, "Long"),
            new ImportedPoint(10.005, 14, CueColour.Orange, "Late")])], Tolerance);

        Assert.Equal(2, outcome.SavedLoopsAdded);
        var loops = await Markers(_a, MarkerKind.Loop);
        Assert.Equal(3, loops.Count);
        Assert.All(loops, l => Assert.False(l.IsActiveLoop));
    }

    [Fact]
    public async Task A_memory_cue_never_matches_a_loop_with_the_same_start()
    {
        await AddMarker(new Marker { TrackId = _a, Kind = MarkerKind.Loop, PositionSecs = 10, EndSecs = 14 });

        var outcome = await _service.ApplyTracksAsync([Import(_a, points: [new ImportedPoint(10, null, CueColour.Red, null)])], Tolerance);

        Assert.Equal(1, outcome.MemoryCuesAdded);
        Assert.Single(await Markers(_a, MarkerKind.Memory));
    }

    [Fact]
    public async Task The_cue_point_is_set_when_absent_and_never_overwritten()
    {
        await AddMarker(new Marker { TrackId = _a, Kind = MarkerKind.Cue, PositionSecs = 7 });

        var outcome = await _service.ApplyTracksAsync([Import(_a, cue: 3), Import(_b, cue: 4)], Tolerance);

        Assert.Equal(1, outcome.CuePointsSet);
        Assert.Equal(7, Assert.Single(await Markers(_a, MarkerKind.Cue)).PositionSecs);
        Assert.Equal(4, Assert.Single(await Markers(_b, MarkerKind.Cue)).PositionSecs);
    }

    [Fact]
    public async Task Applying_the_same_batch_twice_adds_nothing_the_second_time()
    {
        IReadOnlyList<TrackImport> batch =
        [
            Import(_a, hot: [new HotCue(1, 5, CueColour.Pink)],
                points: [new ImportedPoint(20, null, CueColour.Red, "M"), new ImportedPoint(30, 34, CueColour.Orange, "L")],
                cue: 2),
        ];

        var first = await _service.ApplyTracksAsync(batch, Tolerance);
        var second = await _service.ApplyTracksAsync(batch, Tolerance);

        Assert.Equal(new TrackImportOutcome(1, 1, 1, 1, 0), first);
        Assert.Equal(new TrackImportOutcome(0, 0, 0, 0, 0), second);
    }

    [Fact]
    public async Task An_unknown_track_is_skipped_without_throwing()
    {
        var outcome = await _service.ApplyTracksAsync([
            Import(Guid.NewGuid(), hot: [new HotCue(0, 1, CueColour.Red)], cue: 1, bpm: 128, downbeat: 0.1),
            Import(_a, cue: 2)], Tolerance);

        Assert.Equal(new TrackImportOutcome(0, 0, 0, 1, 0), outcome);
    }

    [Fact]
    public async Task A_new_crate_gets_its_songs_in_order()
    {
        var outcome = await _service.ApplyCratesAsync([new CrateImport(" Sets / Friday ", [_c, _a, _b])]);

        Assert.Equal(new CrateImportOutcome(1, 0, 3), outcome);
        Assert.Equal([_c, _a, _b], await CrateSongs("Sets / Friday"));
    }

    [Fact]
    public async Task An_existing_crate_gets_only_the_missing_songs_after_its_own()
    {
        var crates = new CrateService(_factory);
        var id = await crates.CreateAsync("Warmup");
        await crates.AddTrackAsync(id, _b);

        var outcome = await _service.ApplyCratesAsync([new CrateImport("warmup", [_a, _b, _c])]);

        Assert.Equal(new CrateImportOutcome(0, 1, 2), outcome);
        Assert.Equal([_b, _a, _c], await CrateSongs("Warmup"));
        Assert.Equal(new CrateImportOutcome(0, 0, 0), await _service.ApplyCratesAsync([new CrateImport("Warmup", [_a, _b, _c])]));
    }

    [Fact]
    public async Task Unknown_songs_in_a_crate_are_skipped()
    {
        var outcome = await _service.ApplyCratesAsync([new CrateImport("Mixed", [Guid.NewGuid(), _a])]);

        Assert.Equal(new CrateImportOutcome(1, 0, 1), outcome);
        Assert.Equal([_a], await CrateSongs("Mixed"));
    }

    private async Task<List<Guid>> CrateSongs(string name)
    {
        await using var db = _factory.CreateDbContext();
        return await db.CrateTracks.Where(x => x.Crate.Name == name).OrderBy(x => x.Position).Select(x => x.TrackId).ToListAsync();
    }
}
