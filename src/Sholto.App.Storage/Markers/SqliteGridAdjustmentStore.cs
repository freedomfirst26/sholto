using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Stores;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;
using ImportedGrid = Sholto.App.Analysis.Stores.ImportedGrid;

namespace Sholto.App.Storage.Markers;

/// <summary>SQLite-backed store for per-track manual beatgrid corrections
/// (BPM override + phase offset). Tiny rows, keyed by track path. A missing
/// row = the track has never been hand-tuned.</summary>
internal sealed class SqliteGridAdjustmentStore(IDbContextFactory<SholtoDbContext> factory) : IGridAdjustmentStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    /// <summary>Returns the saved adjustment for the track, or null if no adjustment has
    /// been saved or it was made against a different grid version (the row is kept).</summary>
    public async Task<SavedGridAdjustment?> TryGetAsync(string filePath, int gridVersion)
    {
        await using var db = _factory.CreateDbContext();
        var row = await db.GridAdjustments
            .AsNoTracking()
            .Where(g => g.Track.Path == filePath && g.GridVersion == gridVersion)
            .Select(g => new { g.BpmOverride, g.OffsetSec })
            .FirstOrDefaultAsync();
        return row is null ? null : new SavedGridAdjustment(row.BpmOverride, row.OffsetSec);
    }

    /// <summary>The grid a library import stored for the track, or null when none was imported.</summary>
    public async Task<ImportedGrid?> TryGetImportedAsync(string filePath)
    {
        await using var db = _factory.CreateDbContext();
        var row = await db.ImportedGrids
            .AsNoTracking()
            .Where(g => g.Track.Path == filePath)
            .Select(g => new { g.Bpm, g.DownbeatSec })
            .FirstOrDefaultAsync();
        return row is null ? null : new ImportedGrid(row.Bpm, row.DownbeatSec);
    }

    /// <summary>Upsert the adjustment for a track. Pass bpmOverride=null to mean
    /// "use detected BPM" while still recording a phase offset.</summary>
    public async Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        await using var db = _factory.CreateDbContext();
        var track = await db.Tracks.FirstOrDefaultAsync(t => t.Path == filePath);
        if (track is null) return;

        var existing = await db.GridAdjustments.FindAsync(track.Id);
        if (existing is null)
        {
            db.GridAdjustments.Add(new GridAdjustment
            {
                TrackId = track.Id,
                BpmOverride = bpmOverride,
                OffsetSec = offsetSec,
                GridVersion = gridVersion,
            });
        }
        else
        {
            existing.BpmOverride = bpmOverride;
            existing.OffsetSec = offsetSec;
            existing.GridVersion = gridVersion;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Remove any saved adjustment for the track — resets its grid to
    /// the madmom detection on next load.</summary>
    public async Task ClearAsync(string filePath)
    {
        await using var db = _factory.CreateDbContext();
        var track = await db.Tracks.FirstOrDefaultAsync(t => t.Path == filePath);
        if (track is null) return;
        var existing = await db.GridAdjustments.FindAsync(track.Id);
        if (existing is not null)
        {
            db.GridAdjustments.Remove(existing);
            await db.SaveChangesAsync();
        }
    }
}
