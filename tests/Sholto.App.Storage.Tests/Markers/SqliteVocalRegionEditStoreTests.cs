using Sholto.App.Analysis.Stores;
using Sholto.App.Library;
using Sholto.App.Storage.Library;
using Sholto.App.Storage.Markers;

namespace Sholto.App.Storage.Tests.Markers;

public class SqliteVocalRegionEditStoreTests
{
    private static async Task<(SqliteVocalRegionEditStore Store, string File, TempSqliteDatabase Temp)> OpenAsync()
    {
        var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        await new SqliteTrackCatalog(factory).UpsertAsync([new Track(file, "T", "A", TimeSpan.FromMinutes(3), "House")]);
        return (new SqliteVocalRegionEditStore(factory), file, temp);
    }

    [Fact]
    public async Task Edits_come_back_in_the_order_they_were_saved_and_clear_removes_them()
    {
        var (store, file, temp) = await OpenAsync();
        using (temp)
        {
            Assert.Empty(await store.GetAsync(file));

            await store.AddAsync(file, new VocalRegionChange(5, 8, VocalRegionEditKind.Erase));
            await store.AddAsync(file, new VocalRegionChange(1, 2, VocalRegionEditKind.Add));

            Assert.Equal(
                [new VocalRegionChange(5, 8, VocalRegionEditKind.Erase), new VocalRegionChange(1, 2, VocalRegionEditKind.Add)],
                await store.GetAsync(file));

            await store.ClearAsync(file);
            Assert.Empty(await store.GetAsync(file));
        }
    }

    [Fact]
    public async Task A_track_outside_the_library_has_no_edits_and_saving_one_is_ignored()
    {
        var (store, _, temp) = await OpenAsync();
        using (temp)
        {
            await store.AddAsync("/nowhere.mp3", new VocalRegionChange(1, 2, VocalRegionEditKind.Erase));

            Assert.Empty(await store.GetAsync("/nowhere.mp3"));
        }
    }
}
