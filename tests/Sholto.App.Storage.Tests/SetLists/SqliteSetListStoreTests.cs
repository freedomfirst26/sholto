using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.SetLists;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;
using Sholto.App.Storage.SetLists;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Storage.Tests.SetLists;

public sealed class SqliteSetListStoreTests : IAsyncLifetime
{
    private static readonly DateTime Created = new(2026, 12, 1, 20, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Edited = new(2026, 12, 2, 21, 30, 15, 250, DateTimeKind.Utc);

    private readonly TransitionSettings _switching = new(TransitionLength.Sixteen, TransitionStemMove.Switch,
        new TransitionDeckSettings(true, true, true), new TransitionDeckSettings(true, true, true));

    // Each stem column has its own value on one of the two sides, so a mix-up shows.
    private readonly TransitionSettings _riding = new(TransitionLength.Auto, TransitionStemMove.Ride,
        new TransitionDeckSettings(Drums: true, Vocals: false, Instrumental: true), new TransitionDeckSettings(Drums: false, Vocals: true, Instrumental: true));

    private readonly TempSqliteDatabase _temp = new();
    private readonly Guid _set = Guid.NewGuid();
    private IDbContextFactory<SholtoDbContext> _factory = null!;
    private SqliteSetListStore _store = null!;
    private StoredSetEntry _one = null!, _two = null!, _three = null!;

    public async ValueTask InitializeAsync()
    {
        _factory = await new ContextCapturingStorage().OpenAsync(_temp.Path);
        _store = new SqliteSetListStore(_factory);
        _one = await AddSongAsync("Pressure Systems", 356.5);
        _two = await AddSongAsync("Low Tide", 370.25);
        _three = await AddSongAsync("Glass Harbour", 353.3);
    }

    public ValueTask DisposeAsync()
    {
        _temp.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Three_songs_and_two_joins_come_back_with_every_field()
    {
        StoredSetJoin[] joins =
        [
            Join(_one, _two),
            new(_two.Id, _three.Id, 160, 0, _riding, 308.43, 0.12, 124.5, 125, "on the drop"),
        ];

        Assert.Equal(SetListSaveOutcome.Saved, await _store.SaveAsync(Set([_one, _two, _three], joins), 0));

        var found = await FindAsync();
        Assert.Equal((_set, "Harbour Friday", 1, Created, Edited), (found.Id, found.Name, found.Revision, found.CreatedAt, found.UpdatedAt));
        Assert.Equal((DateTimeKind.Utc, DateTimeKind.Utc), (found.CreatedAt.Kind, found.UpdatedAt.Kind));
        Assert.Equal([_one, _two, _three], found.Entries);
        Assert.Equal(joins, found.Joins);
        Assert.Equal(["Auto Ride", "Sixteen Switch"], await TextsAsync("SELECT Length || ' ' || StemMove AS Value FROM SetListJoins ORDER BY Length"));
    }

    [Fact]
    public async Task The_same_song_twice_keeps_two_places()
    {
        var again = _one with { Id = Guid.NewGuid() };

        await _store.SaveAsync(Set([_one, _two, again]), 0);

        Assert.Equal([_one, _two, again], (await FindAsync()).Entries);
    }

    [Fact]
    public async Task A_reorder_keeps_the_place_ids_and_numbers_them_from_zero()
    {
        await _store.SaveAsync(Set([_one, _two, _three]), 0);

        Assert.Equal(SetListSaveOutcome.Saved, await _store.SaveAsync(Set([_three, _one, _two]), 1));

        await using var db = _factory.CreateDbContext();
        var rows = await db.SetListEntries.OrderBy(e => e.Position).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal([(_three.Id, 0), (_one.Id, 1), (_two.Id, 2)], rows.Select(e => (e.Id, e.Position)));
        Assert.Equal(2, (await FindAsync()).Revision);
    }

    [Fact]
    public async Task A_join_whose_songs_are_no_longer_neighbours_is_kept_but_not_counted_as_planned()
    {
        var join = Join(_one, _two);
        await _store.SaveAsync(Set([_one, _two, _three], [join]), 0);
        Assert.Equal(1, Assert.Single(await _store.ListAsync()).JoinsPlanned);

        await _store.SaveAsync(Set([_one, _three, _two], [join]), 1);

        Assert.Equal([join], (await FindAsync()).Joins);
        Assert.Equal(0, Assert.Single(await _store.ListAsync()).JoinsPlanned);
    }

    [Fact]
    public async Task Removing_a_place_removes_its_joins_even_when_the_save_still_lists_them()
    {
        StoredSetJoin[] joins = [Join(_one, _two), Join(_two, _three), Join(_one, _three)];
        await _store.SaveAsync(Set([_one, _two, _three], joins), 0);

        Assert.Equal(SetListSaveOutcome.Saved, await _store.SaveAsync(Set([_one, _three], joins), 1));

        var found = await FindAsync();
        Assert.Equal([_one, _three], found.Entries);
        Assert.Equal([joins[2]], found.Joins);
        Assert.Equal((1, 2, 1), await CountsAsync());
    }

    [Fact]
    public async Task A_save_changes_the_joins_it_lists_and_deletes_the_others()
    {
        await _store.SaveAsync(Set([_one, _two, _three], [Join(_one, _two), Join(_two, _three)]), 0);
        var changed = Join(_one, _two) with { FromBar = 120, Settings = _riding, Note = "short" };

        await _store.SaveAsync(Set([_one, _two, _three], [changed]), 1);

        Assert.Equal([changed], (await FindAsync()).Joins);
    }

    [Fact]
    public async Task A_stale_save_or_delete_leaves_the_old_rows()
    {
        StoredSetJoin[] joins = [Join(_one, _two)];
        await _store.SaveAsync(Set([_one, _two], joins), 0);
        await _store.SaveAsync(Set([_one, _two], joins), 1);

        Assert.Equal(SetListSaveOutcome.Stale, await _store.SaveAsync(Set([_three], name: "Other"), 1));
        Assert.Equal(SetListSaveOutcome.Stale, await _store.SaveAsync(Set([_three], name: "Other"), 0));
        Assert.Equal(SetListSaveOutcome.Stale, await _store.DeleteAsync(_set, 1));

        var found = await FindAsync();
        Assert.Equal(("Harbour Friday", 2), (found.Name, found.Revision));
        Assert.Equal([_one, _two], found.Entries);
        Assert.Equal(joins, found.Joins);
    }

    [Fact]
    public async Task Of_two_saves_at_once_from_the_same_revision_one_is_stale()
    {
        await _store.SaveAsync(Set([_one]), 0);

        var outcomes = await Task.WhenAll(
            Task.Run(() => _store.SaveAsync(Set([_one, _two]), 1), TestContext.Current.CancellationToken),
            Task.Run(() => _store.SaveAsync(Set([_one, _three]), 1), TestContext.Current.CancellationToken));

        Assert.Equal([SetListSaveOutcome.Saved, SetListSaveOutcome.Stale], outcomes.Order());
        Assert.Equal(2, (await FindAsync()).Revision);
    }

    [Fact]
    public async Task A_name_is_taken_whatever_its_case_but_a_set_may_recase_its_own()
    {
        await _store.SaveAsync(Set([_one]), 0);

        var other = Set([], name: "harbour friday") with { Id = Guid.NewGuid() };
        Assert.Equal(SetListSaveOutcome.NameTaken, await _store.SaveAsync(other, 0));
        Assert.Equal(SetListSaveOutcome.Saved, await _store.SaveAsync(Set([_one], name: "harbour friday"), 1));

        Assert.Equal((_set, "harbour friday"), (await FindAsync()) is var s ? (s.Id, s.Name) : default);
        Assert.Single(await _store.ListAsync());
    }

    [Fact]
    public async Task A_name_taken_between_the_check_and_the_write_is_reported_and_nothing_is_saved()
    {
        // The trigger stands in for the other writer: it takes the name just before the row goes in.
        await using (var db = _factory.CreateDbContext())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER TakeTheName BEFORE INSERT ON SetLists WHEN NEW.Id <> 'other' BEGIN
                    INSERT INTO SetLists (Id, Name, Revision, CreatedAt, UpdatedAt) VALUES ('other', NEW.Name, 1, NEW.CreatedAt, NEW.UpdatedAt);
                END;
                """, TestContext.Current.CancellationToken);

        Assert.Equal(SetListSaveOutcome.NameTaken, await _store.SaveAsync(Set([_one]), 0));

        Assert.Equal((0, 0, 0), await CountsAsync());
    }

    [Fact]
    public async Task An_unknown_song_or_set_saves_nothing()
    {
        Assert.Equal(SetListSaveOutcome.UnknownSong, await _store.SaveAsync(Set([_one, _two with { TrackId = Guid.NewGuid() }]), 0));
        Assert.Equal(SetListSaveOutcome.NotFound, await _store.SaveAsync(Set([_one]), 1));
        Assert.Equal(SetListSaveOutcome.NotFound, await _store.DeleteAsync(_set, 1));

        Assert.Null(await _store.FindAsync(_set));
        Assert.Equal((0, 0, 0), await CountsAsync());
    }

    [Fact]
    public async Task Deleting_the_set_empties_all_three_tables()
    {
        await _store.SaveAsync(Set([_one, _two, _three], [Join(_one, _two), Join(_two, _three)]), 0);
        Assert.Equal((1, 3, 2), await CountsAsync());

        Assert.Equal(SetListSaveOutcome.Saved, await _store.DeleteAsync(_set, 1));

        Assert.Equal((0, 0, 0), await CountsAsync());
    }

    [Fact]
    public async Task A_song_used_by_a_set_cannot_be_deleted_from_the_library()
    {
        await _store.SaveAsync(Set([_one]), 0);
        await using var db = _factory.CreateDbContext();

        var error = await Assert.ThrowsAsync<SqliteException>(() =>
            db.Tracks.Where(t => t.Id == _one.TrackId).ExecuteDeleteAsync(TestContext.Current.CancellationToken));

        Assert.Contains("FOREIGN KEY", error.Message);
        Assert.Equal([_one], (await FindAsync()).Entries);
    }

    [Fact]
    public async Task The_list_shows_the_newest_edit_first_with_its_counts()
    {
        var older = Set([_one, _two, _three], [Join(_one, _two), Join(_two, _three)]);
        var newer = Set([], name: "Closing") with { Id = Guid.NewGuid(), UpdatedAt = Edited.AddHours(1) };
        await _store.SaveAsync(newer, 0);
        await _store.SaveAsync(older, 0);

        Assert.Equal(
            [
                new SetListSummary(newer.Id, "Closing", 1, 0, 0, Edited.AddHours(1)),
                new SetListSummary(_set, "Harbour Friday", 1, 3, 2, Edited),
            ],
            await _store.ListAsync());
    }

    private StoredSetList Set(StoredSetEntry[] entries, StoredSetJoin[]? joins = null, string name = "Harbour Friday") =>
        new(_set, name, 0, Created, Edited, entries, joins ?? []);

    private StoredSetJoin Join(StoredSetEntry from, StoredSetEntry to) =>
        new(from.Id, to.Id, 152, 16, _switching, 294.19, 30.84, 124, 124.5, "");

    private async Task<StoredSetList> FindAsync()
    {
        var found = await _store.FindAsync(_set);
        Assert.NotNull(found);
        return found;
    }

    private async Task<StoredSetEntry> AddSongAsync(string title, double seconds)
    {
        await using var db = _factory.CreateDbContext();
        var track = new Track { Path = $"/music/{title}.flac", Title = title, Artist = $"{title} artist", DurationSecs = seconds };
        db.Tracks.Add(track);
        await db.SaveChangesAsync();
        return new StoredSetEntry(Guid.NewGuid(), track.Id, track.Path, track.Title, track.Artist, seconds);
    }

    private async Task<(int Sets, int Entries, int Joins)> CountsAsync()
    {
        await using var db = _factory.CreateDbContext();
        return (await db.SetLists.CountAsync(), await db.SetListEntries.CountAsync(), await db.SetListJoins.CountAsync());
    }

    private async Task<List<string>> TextsAsync(string sql)
    {
        await using var db = _factory.CreateDbContext();
        return await db.Database.SqlQueryRaw<string>(sql).ToListAsync();
    }
}
