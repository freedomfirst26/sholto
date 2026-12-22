using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis.Stores;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage.Markers;

/// <summary>SQLite-backed store for per-track hand edits of the vocal bars, keyed by track path. A track with no
/// rows has never been edited.</summary>
internal sealed class SqliteVocalRegionEditStore(IDbContextFactory<SholtoDbContext> factory) : IVocalRegionEditStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public async Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.VocalRegionEdits
            .AsNoTracking()
            .Where(e => e.Track.Path == filePath)
            .OrderBy(e => e.Id)
            .Select(e => new { e.StartSec, e.EndSec, e.Kind })
            .ToListAsync();
        return rows.Select(r => new VocalRegionChange(r.StartSec, r.EndSec, r.Kind)).ToList();
    }

    public async Task AddAsync(string filePath, VocalRegionChange change)
    {
        await using var db = _factory.CreateDbContext();
        var track = await db.Tracks.FirstOrDefaultAsync(t => t.Path == filePath);
        if (track is null) return;
        db.VocalRegionEdits.Add(new VocalRegionEdit
        {
            TrackId = track.Id,
            StartSec = change.StartSec,
            EndSec = change.EndSec,
            Kind = change.Kind,
        });
        await db.SaveChangesAsync();
    }

    public async Task ClearAsync(string filePath)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.VocalRegionEdits.Where(e => e.Track.Path == filePath).ToListAsync();
        if (rows.Count == 0) return;
        db.VocalRegionEdits.RemoveRange(rows);
        await db.SaveChangesAsync();
    }
}
