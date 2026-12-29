using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Library;
using Sholto.App.Storage.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Storage.Tests.Backup;

/// <summary>A library as Sholto v1.4.2 left it, with every table filled, opened by today's Sholto: every migration
/// added since runs, and every value the DJ had is still there.</summary>
public class LibraryUpgradeTests
{
    /// <summary>The last migration v1.4.2 shipped with.</summary>
    private const string ReleasedMigration = "20261217232203_AddTrackRating";

    /// <summary>The last migration before set lists.</summary>
    private const string BeforeSetLists = "20261220190000_AddHotCueMode";

    private const string TrackA = "0b5c4d1e-3f2a-4b6c-8d7e-9f0a1b2c3d4e";
    private const string TrackB = "1c6d5e2f-4a3b-4c7d-9e8f-0a1b2c3d4e5f";

    // Raw SQL over the v1.4.2 columns: today's entities also write the columns the later migrations add.
    private const string FillSql = $"""
        INSERT INTO Tracks (Id, Path, Title, Artist, Genre, Rating, FileSize, FileMtime, DurationSecs) VALUES
            ('{TrackA}', '/music/Café/a.flac', 'Alpha', 'Zed', 'Techno', 4, 1234567, 1760000000, 361.25),
            ('{TrackB}', '/music/b.mp3', 'Bravo', 'Abe', '', 0, 7654321, 1760000001, 240.5);
        INSERT INTO Settings (Key, Value) VALUES ('music_dir', '/music'), ('theme', 'midnight');
        INSERT INTO BasicAnalyses (TrackId, Data, FileMtime, CreatedAt) VALUES
            ('{TrackA}', x'00FF10203040', 1760000000, '2026-09-01 20:00:00'),
            ('{TrackB}', x'0102', 1760000001, '2026-09-01 20:00:01');
        INSERT INTO KeyAnalyses (TrackId, Data, FileMtime, CreatedAt) VALUES
            ('{TrackA}', x'0A0B', 1760000000, '2026-09-01 20:00:02');
        INSERT INTO BpmOverrides (TrackId, Multiplier) VALUES ('{TrackB}', 2.0);
        INSERT INTO GridAdjustments (TrackId, BpmOverride, OffsetSec, GridVersion) VALUES
            ('{TrackA}', 128.03, -0.0125, 4), ('{TrackB}', NULL, 0.25, 5);
        INSERT INTO Tags (Id, Name, CreatedAt) VALUES (3, 'peak time', '2026-09-02 20:00:00'), (7, 'warmup', '2026-09-02 20:00:01');
        INSERT INTO TrackTags (TrackId, TagId) VALUES ('{TrackA}', 3), ('{TrackA}', 7), ('{TrackB}', 7);
        INSERT INTO Crates (Id, Name, CreatedAt) VALUES (1, 'All Tracks', '2026-09-03 20:00:00'), (5, 'Friday', '2026-09-03 20:00:01');
        INSERT INTO CrateTracks (CrateId, TrackId, Position) VALUES (1, '{TrackA}', 0), (1, '{TrackB}', 1), (5, '{TrackB}', 0);
        INSERT INTO Markers (Id, TrackId, PositionSecs, Kind, Slot, Colour, Label, CreatedAt) VALUES
            (1, '{TrackA}', 12.5, 'Memory', NULL, NULL, NULL, '2026-09-04 20:00:00'),
            (2, '{TrackA}', 30.0, 'Hot', 0, 6, NULL, '2026-09-04 20:00:01'),
            (3, '{TrackA}', 95.75, 'Hot', 7, 0, 'Drop', '2026-09-04 20:00:02'),
            (4, '{TrackA}', 1.5, 'Cue', NULL, NULL, NULL, '2026-09-04 20:00:03'),
            (8, '{TrackA}', 300.0, 'Out', NULL, NULL, 'mix out', '2026-09-04 20:00:04'),
            (9, '{TrackB}', 8.0, 'In', NULL, NULL, NULL, '2026-09-04 20:00:05');
        INSERT INTO MarkerLinks (Id, FromMarkerId, ToMarkerId, Transition, Amount, CreatedAt) VALUES
            (2, 8, 9, 'Echo', 32.0, '2026-09-05 20:00:00');
        """;

    [Fact]
    public async Task A_filled_v1_4_2_library_keeps_every_value_through_all_the_new_migrations()
    {
        using var temp = new TempSqliteDatabase();
        var newer = await CreateReleasedLibraryAsync(temp.Path);
        Assert.True(newer.Length >= 4, "v1.4.2 is followed by at least the saved loop, imported grid, vocal edit and hot-cue mode migrations");
        var columns = Columns(temp.Path);
        var before = Rows(temp.Path, columns);
        Assert.All(before, table => Assert.NotEmpty(table.Value));   // the library really is filled, every table

        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);

        await using (var db = factory.CreateDbContext())
        {
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(newer, (await db.Database.GetAppliedMigrationsAsync()).TakeLast(newer.Length));
        }
        var after = Rows(temp.Path, columns);
        foreach (var (table, rows) in before) Assert.Equal(rows, after[table]);
        Assert.Empty(Query(temp.Path, "SELECT \"table\" FROM pragma_foreign_key_check;"));
        Assert.Equal(["ok"], Query(temp.Path, "PRAGMA integrity_check;"));
        // What the new columns say about a point saved before them: no loop end, not active, plays on.
        Assert.Equal(["NULL|0|0"], Query(temp.Path, "SELECT DISTINCT quote(EndSecs) || '|' || IsActiveLoop || '|' || HotCueMode FROM Markers;"));
    }

    [Fact]
    public async Task The_upgraded_library_reads_back_through_the_stores_the_app_uses()
    {
        using var temp = new TempSqliteDatabase();
        await CreateReleasedLibraryAsync(temp.Path);

        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);

        var tracks = (await new SqliteTrackCatalog(factory).ListAsync()).ToDictionary(t => t.Id, t => t.Track);
        Assert.Equal(2, tracks.Count);
        Assert.Equal(("/music/Café/a.flac", "Techno", 4),
            (tracks[Guid.Parse(TrackA)].FilePath, tracks[Guid.Parse(TrackA)].Genre, tracks[Guid.Parse(TrackA)].Rating));
        Assert.Equal(
            [new HotCue(0, 30.0, CueColour.Blue), new HotCue(7, 95.75, CueColour.Pink, "Drop")],
            await new HotCueService(factory).ListAsync(Guid.Parse(TrackA)));
        Assert.Equal(
            [new MemoryPoint(1, 12.5, null, CueColour.Red, null, false)],
            await new SqliteMemoryPointStore(factory).ListAsync(Guid.Parse(TrackA)));
    }

    [Fact]
    public async Task Adding_set_lists_keeps_every_row_and_starts_with_none()
    {
        using var temp = new TempSqliteDatabase();
        await CreateReleasedLibraryAsync(temp.Path);
        await using (var db = new SholtoDbContext(((ISholtoDbContextOptionsFactory)new SholtoDbContextOptionsFactory()).Create(temp.Path)))
            await db.GetService<IMigrator>().MigrateAsync(BeforeSetLists, TestContext.Current.CancellationToken);
        using (var connection = Open(temp.Path))
        using (var fill = connection.CreateCommand())
        {
            fill.CommandText = $"""
                INSERT INTO ImportedGrids (TrackId, Bpm, DownbeatSec, ImportedAt) VALUES ('{TrackB}', 127.5, 0.31, '2026-12-01 20:00:00');
                INSERT INTO VocalRegionEdits (Id, TrackId, StartSec, EndSec, Kind) VALUES (4, '{TrackA}', 10.5, 20.25, 1);
                """;
            fill.ExecuteNonQuery();
        }
        var columns = Columns(temp.Path);
        var before = Rows(temp.Path, columns);
        Assert.All(before, table => Assert.NotEmpty(table.Value));

        await new ContextCapturingStorage().OpenAsync(temp.Path);

        var after = Columns(temp.Path);
        string[] added = ["SetListEntries", "SetListJoins", "SetLists", "VocalDetections"];
        Assert.Equal(added, after.Keys.Except(columns.Keys).Order(StringComparer.Ordinal));
        foreach (var (table, names) in columns) Assert.Equal(names, after[table]);
        var rows = Rows(temp.Path, after);
        foreach (var (table, old) in before) Assert.Equal(old, rows[table]);
        Assert.All(added, table => Assert.Empty(rows[table]));
        Assert.Equal(["ok"], Query(temp.Path, "PRAGMA integrity_check;"));
    }

    /// <summary>Builds the library at v1.4.2's schema, fills it, and returns the migrations added since.</summary>
    private async Task<string[]> CreateReleasedLibraryAsync(string path)
    {
        await using var db = new SholtoDbContext(((ISholtoDbContextOptionsFactory)new SholtoDbContextOptionsFactory()).Create(path));
        await db.GetService<IMigrator>().MigrateAsync(ReleasedMigration);
        using (var connection = Open(path))
        using (var fill = connection.CreateCommand())
        {
            fill.CommandText = FillSql;
            fill.ExecuteNonQuery();
        }
        return (await db.Database.GetPendingMigrationsAsync()).ToArray();
    }

    /// <summary>Every table of the library and its columns, as they are now.</summary>
    private Dictionary<string, string[]> Columns(string path) =>
        Query(path, "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT LIKE '\\_\\_EF%' ESCAPE '\\';")
            .ToDictionary(table => table, table => Query(path, $"SELECT name FROM pragma_table_info('{table}');").ToArray());

    /// <summary>Every row of those tables, those columns only, each value as an SQL literal (so type, precision and
    /// bytes all count).</summary>
    private Dictionary<string, List<string>> Rows(string path, Dictionary<string, string[]> columns) =>
        columns.ToDictionary(t => t.Key, t => Query(path,
            $"SELECT {string.Join(" || '|' || ", t.Value.Select(c => $"quote(\"{c}\")"))} AS Row FROM \"{t.Key}\" ORDER BY Row;"));

    private List<string> Query(string path, string sql)
    {
        using var connection = Open(path);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string>();
        while (reader.Read()) rows.Add(reader.GetString(0));
        return rows;
    }

    private SqliteConnection Open(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        connection.Open();
        return connection;
    }
}
