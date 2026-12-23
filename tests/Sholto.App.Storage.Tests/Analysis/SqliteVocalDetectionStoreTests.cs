using Microsoft.EntityFrameworkCore;
using Sholto.App.Library;
using Sholto.App.Storage.Analysis;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Library;
using Sholto.Data.VocalClash;

namespace Sholto.App.Storage.Tests.Analysis;

public sealed class SqliteVocalDetectionStoreTests : IAsyncLifetime
{
    private readonly TempSqliteDatabase _temp = new();
    private IDbContextFactory<SholtoDbContext> _factory = null!;
    private SqliteVocalDetectionStore _store = null!;
    private string _file = null!;

    public async ValueTask InitializeAsync()
    {
        _factory = await new ContextCapturingStorage().OpenAsync(_temp.Path);
        _store = new SqliteVocalDetectionStore(_factory);
        _file = Path.Combine(Path.GetDirectoryName(_temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(_file, [1, 2, 3]);
        await new SqliteTrackCatalog(_factory).UpsertAsync([new Track(_file, "T", "A", TimeSpan.FromMinutes(3), "House")]);
    }

    public ValueTask DisposeAsync()
    {
        _temp.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task A_song_never_scanned_is_not_known()
    {
        Assert.Null(await _store.TryGetAsync(_file));
        Assert.Null(await _store.TryGetAsync("/nowhere.mp3"));
    }

    [Fact]
    public async Task A_song_scanned_with_no_vocals_is_empty_not_unknown()
    {
        await _store.PutAsync(_file, []);

        var regions = await _store.TryGetAsync(_file);
        Assert.NotNull(regions);
        Assert.Empty(regions);
        Assert.Equal(["[]"], await StoredAsync());
    }

    [Fact]
    public async Task The_regions_come_back_exactly_and_a_new_scan_replaces_them()
    {
        await _store.PutAsync(_file, [new VocalRegion(1, 2)]);
        VocalRegion[] regions = [new(10.123456789, 20.5), new(61.0 / 3, 95)];

        await _store.PutAsync(_file, regions);

        Assert.Equal(regions, await _store.TryGetAsync(_file));
        Assert.Equal(["[[10.123456789,20.5],[20.333333333333332,95]]"], await StoredAsync());
    }

    [Fact]
    public async Task A_changed_file_time_makes_the_scan_unknown_again()
    {
        await _store.PutAsync(_file, [new VocalRegion(1, 2)]);

        File.SetLastWriteTimeUtc(_file, File.GetLastWriteTimeUtc(_file).AddMinutes(1));

        Assert.Null(await _store.TryGetAsync(_file));
    }

    [Fact]
    public async Task A_file_outside_the_library_is_not_saved()
    {
        var stray = Path.Combine(Path.GetDirectoryName(_file)!, "stray.mp3");
        await File.WriteAllBytesAsync(stray, [1], TestContext.Current.CancellationToken);

        await _store.PutAsync(stray, [new VocalRegion(1, 2)]);

        Assert.Null(await _store.TryGetAsync(stray));
        Assert.Empty(await StoredAsync());
    }

    private async Task<List<string>> StoredAsync()
    {
        await using var db = _factory.CreateDbContext();
        return await db.VocalDetections.Select(v => v.Regions).ToListAsync();
    }
}
