using Sholto.App.Library;
using Sholto.App.Storage.Library;

namespace Sholto.App.Storage.Tests.Library;

public class SqliteTrackCatalogRatingTests
{
    private static async Task<(SqliteTrackCatalog Catalog, string File, TempSqliteDatabase Db)> OpenAsync()
    {
        var temp = new TempSqliteDatabase();
        var factory = await new ContextCapturingStorage().OpenAsync(temp.Path);
        var file = Path.Combine(Path.GetDirectoryName(temp.Path)!, "a.mp3");
        await File.WriteAllBytesAsync(file, [1, 2, 3]);
        return (new SqliteTrackCatalog(factory), file, temp);
    }

    private static Track Song(string file, int rating = 0) =>
        new(file, "T", "A", TimeSpan.FromMinutes(3), "", rating);

    [Fact]
    public async Task A_track_starts_unrated_and_a_set_rating_is_listed_and_cleared_with_zero()
    {
        var (catalog, file, db) = await OpenAsync();
        using var _ = db;
        var result = await catalog.UpsertAsync([Song(file)]);
        var id = result.PathToId[file];
        Assert.Equal(0, Assert.Single(await catalog.ListAsync()).Track.Rating);

        await catalog.SetRatingAsync(id, 4);
        Assert.Equal(4, Assert.Single(await catalog.ListAsync()).Track.Rating);

        await catalog.SetRatingAsync(id, 0);
        Assert.Equal(0, Assert.Single(await catalog.ListAsync()).Track.Rating);
    }

    [Fact]
    public async Task A_rating_from_the_file_fills_an_unrated_track_but_never_overwrites_one_set_here()
    {
        var (catalog, file, db) = await OpenAsync();
        using var _ = db;
        var first = await catalog.UpsertAsync([Song(file, rating: 2)]);
        Assert.Equal(2, first.PathToRating![file]);

        await catalog.SetRatingAsync(first.PathToId[file], 5);
        var again = await catalog.UpsertAsync([Song(file, rating: 1)]);

        Assert.Equal(5, again.PathToRating![file]);
    }

    [Fact]
    public async Task A_scan_with_a_file_rating_fills_a_track_the_user_cleared_to_zero()
    {
        var (catalog, file, db) = await OpenAsync();
        using var _ = db;
        var first = await catalog.UpsertAsync([Song(file)]);

        var again = await catalog.UpsertAsync([Song(file, rating: 3)]);

        Assert.Equal(3, again.PathToRating![file]);
        Assert.Equal(first.PathToId[file], again.PathToId[file]);
    }

    [Fact]
    public async Task A_rating_out_of_range_is_stored_clamped()
    {
        var (catalog, file, db) = await OpenAsync();
        using var _ = db;
        var id = (await catalog.UpsertAsync([Song(file)])).PathToId[file];

        await catalog.SetRatingAsync(id, 9);

        Assert.Equal(5, Assert.Single(await catalog.ListAsync()).Track.Rating);
    }

    [Fact]
    public async Task Filling_many_ratings_sets_the_unrated_tracks_clamped_and_keeps_the_rated_one()
    {
        var (catalog, file, db) = await OpenAsync();
        using var _ = db;
        var folder = Path.GetDirectoryName(file)!;
        var files = new[] { file, Path.Combine(folder, "b.mp3"), Path.Combine(folder, "c.mp3") };
        foreach (var f in files) await File.WriteAllBytesAsync(f, [1]);
        var ids = (await catalog.UpsertAsync([.. files.Select(f => Song(f))])).PathToId;
        await catalog.SetRatingAsync(ids[files[1]], 2);

        await catalog.FillRatingsAsync([(ids[files[0]], 4), (ids[files[1]], 5), (ids[files[2]], 9), (Guid.NewGuid(), 3)]);

        var stored = (await catalog.ListAsync()).ToDictionary(t => t.Id, t => t.Track.Rating);
        Assert.Equal([4, 2, 5], files.Select(f => stored[ids[f]]));
    }
}
