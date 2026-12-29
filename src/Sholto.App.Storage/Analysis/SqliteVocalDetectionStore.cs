using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis.Stores;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;
using Sholto.Data.VocalClash;

namespace Sholto.App.Storage.Analysis;

/// <summary>SQLite-backed store for detected vocal bars, one row per track. Invalidated the way <see cref="BasicAnalysisStore"/>
/// is: the stored file time against the one on disk.</summary>
internal sealed class SqliteVocalDetectionStore(IDbContextFactory<SholtoDbContext> factory) : IVocalDetectionStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public async Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath)
    {
        if (!File.Exists(filePath)) return null;
        long mtime = FileTime(filePath);

        await using var db = _factory.CreateDbContext();
        var json = await db.VocalDetections
            .AsNoTracking()
            .Where(v => v.Track.Path == filePath && v.FileMtime == mtime)
            .Select(v => v.Regions)
            .FirstOrDefaultAsync();
        return json is null ? null : Decode(json);
    }

    public async Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions)
    {
        if (!File.Exists(filePath)) return;
        long mtime = FileTime(filePath);

        await using var db = _factory.CreateDbContext();
        // Takes the write lock at once: the same song on both decks may be saved twice at the same moment.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var track = await db.Tracks.AsNoTracking().FirstOrDefaultAsync(t => t.Path == filePath);
        if (track is null) return;

        var row = await db.VocalDetections.FindAsync(track.Id);
        if (row is null)
        {
            row = new VocalDetection { TrackId = track.Id };
            db.VocalDetections.Add(row);
        }
        row.Regions = Encode(regions);
        row.FileMtime = mtime;
        row.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private long FileTime(string filePath) => new DateTimeOffset(File.GetLastWriteTimeUtc(filePath)).ToUnixTimeSeconds();

    private string Encode(IReadOnlyList<VocalRegion> regions) =>
        JsonSerializer.Serialize(regions.Select(r => new[] { r.StartSec, r.EndSec }));

    private IReadOnlyList<VocalRegion> Decode(string json) =>
        JsonSerializer.Deserialize<double[][]>(json)!.Select(pair => new VocalRegion(pair[0], pair[1])).ToList();
}
