using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Import;
using Sholto.App.Storage.Entities;
using Sholto.App.Storage.Library;
using Sholto.App.Storage.Markers;
using ImportedGrid = Sholto.App.Analysis.Stores.ImportedGrid;

namespace Sholto.App.Storage.Tests.Markers;

public class ImportedGridStoreTests
{
    [Fact]
    public async Task Reimporting_a_grid_replaces_the_row_and_the_store_reads_the_latest()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var track = new Track { Path = "/music/a.flac", Title = "A", Artist = "X" };
        await using (var db = factory.CreateDbContext())
        {
            db.Tracks.Add(track);
            await db.SaveChangesAsync();
        }
        var import = new SqliteLibraryImportStore(factory);
        var store = new SqliteGridAdjustmentStore(factory);

        Assert.Equal(1, (await import.ApplyTracksAsync([new TrackImport(track.Id, [], [], null, 124, 0.25)], 0.001)).GridsStored);
        Assert.Equal(1, (await import.ApplyTracksAsync([new TrackImport(track.Id, [], [], null, 126, 0.5)], 0.001)).GridsStored);

        Assert.Equal(new ImportedGrid(126.0, 0.5), await store.TryGetImportedAsync("/music/a.flac"));
        await using var check = factory.CreateDbContext();
        Assert.Equal(1, await check.ImportedGrids.CountAsync());
    }

    [Fact]
    public async Task A_grid_needs_both_values()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var track = new Track { Path = "/music/a.flac", Title = "A", Artist = "X" };
        await using (var db = factory.CreateDbContext())
        {
            db.Tracks.Add(track);
            await db.SaveChangesAsync();
        }

        var outcome = await new SqliteLibraryImportStore(factory).ApplyTracksAsync([new TrackImport(track.Id, [], [], null, 124, null)], 0.001);

        Assert.Equal(0, outcome.GridsStored);
        Assert.Null(await new SqliteGridAdjustmentStore(factory).TryGetImportedAsync("/music/a.flac"));
    }

    [Fact]
    public async Task An_unknown_path_has_no_imported_grid()
    {
        using var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);

        Assert.Null(await new SqliteGridAdjustmentStore(factory).TryGetImportedAsync("/music/nowhere.flac"));
    }
}
