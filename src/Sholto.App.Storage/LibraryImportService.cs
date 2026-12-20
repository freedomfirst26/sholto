using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Import;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage;

/// <summary>Writes an imported library (rekordbox) into the database in bulk: one context and one save per
/// call. Additive only — what the DJ already has is never overwritten or removed, so applying the same batch
/// twice writes nothing the second time. Unknown track ids are skipped.</summary>
internal sealed class LibraryImportService(IDbContextFactory<SholtoDbContext> factory) : ILibraryImportStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public async Task<TrackImportOutcome> ApplyTracksAsync(IReadOnlyList<TrackImport> tracks, double samePointToleranceSec)
    {
        await using var db = _factory.CreateDbContext();
        var ids = tracks.Select(t => t.TrackId).Distinct().ToList();
        var known = (await db.Tracks.Where(t => ids.Contains(t.Id)).Select(t => t.Id).ToListAsync()).ToHashSet();
        var markers = (await db.Markers
                .Where(m => ids.Contains(m.TrackId)
                            && (m.Kind == MarkerKind.Hot || m.Kind == MarkerKind.Memory
                                || m.Kind == MarkerKind.Loop || m.Kind == MarkerKind.Cue))
                .ToListAsync())
            .ToLookup(m => m.TrackId);
        var grids = await db.ImportedGrids.Where(g => ids.Contains(g.TrackId)).ToDictionaryAsync(g => g.TrackId);

        int hot = 0, memory = 0, loops = 0, cues = 0, gridsStored = 0;
        var now = DateTime.UtcNow;
        // Markers added earlier in this call count as existing, so a track listed twice is still applied once.
        var added = new Dictionary<Guid, List<Marker>>();
        foreach (var track in tracks)
        {
            if (!known.Contains(track.TrackId)) continue;
            if (!added.TryGetValue(track.TrackId, out var mine))
                added[track.TrackId] = mine = [];
            var existing = markers[track.TrackId].ToList();

            var takenPads = existing.Concat(mine).Where(m => m.Kind == MarkerKind.Hot && m.Slot is not null)
                .Select(m => m.Slot!.Value).ToHashSet();
            foreach (var cue in track.HotCues)
            {
                if (!takenPads.Add(cue.Pad)) continue;   // the pad is set already, or an earlier cue took it
                mine.Add(Add(db, new Marker
                {
                    TrackId = track.TrackId, PositionSecs = cue.PositionSec, Kind = MarkerKind.Hot,
                    Slot = cue.Pad, Colour = (int)cue.Colour, Label = cue.Name, CreatedAt = now,
                }));
                hot++;
            }

            foreach (var point in track.Points)
            {
                var kind = point.EndSec is null ? MarkerKind.Memory : MarkerKind.Loop;
                var same = existing.Concat(mine).Any(m => m.Kind == kind
                    && Math.Abs(m.PositionSecs - point.StartSec) <= samePointToleranceSec
                    && (kind == MarkerKind.Memory
                        || (m.EndSecs is { } end && Math.Abs(end - point.EndSec!.Value) <= samePointToleranceSec)));
                if (same) continue;
                mine.Add(Add(db, new Marker
                {
                    TrackId = track.TrackId, PositionSecs = point.StartSec, EndSecs = point.EndSec, Kind = kind,
                    Colour = (int)point.Colour, Label = point.Name, IsActiveLoop = false, CreatedAt = now,
                }));
                if (kind == MarkerKind.Memory) memory++; else loops++;
            }

            if (track.CuePointSec is { } cueSec && !existing.Concat(mine).Any(m => m.Kind == MarkerKind.Cue))
            {
                mine.Add(Add(db, new Marker
                {
                    TrackId = track.TrackId, PositionSecs = cueSec, Kind = MarkerKind.Cue, CreatedAt = now,
                }));
                cues++;
            }

            if (track is { GridBpm: { } bpm, GridDownbeatSec: { } downbeat })
            {
                if (!grids.TryGetValue(track.TrackId, out var grid))
                {
                    grid = new ImportedGrid { TrackId = track.TrackId };
                    db.ImportedGrids.Add(grid);
                    grids[track.TrackId] = grid;
                }
                grid.Bpm = bpm;
                grid.DownbeatSec = downbeat;
                grid.ImportedAt = now;
                gridsStored++;
            }
        }

        await db.SaveChangesAsync();
        return new TrackImportOutcome(hot, memory, loops, cues, gridsStored);
    }

    public async Task<CrateImportOutcome> ApplyCratesAsync(IReadOnlyList<CrateImport> crates)
    {
        await using var db = _factory.CreateDbContext();
        var trackIds = crates.SelectMany(c => c.TrackIds).Distinct().ToList();
        var known = (await db.Tracks.Where(t => trackIds.Contains(t.Id)).Select(t => t.Id).ToListAsync()).ToHashSet();
        // Crate names are NOCASE in the database; the batch's own lookup matches that.
        var byName = new Dictionary<string, Crate>(StringComparer.OrdinalIgnoreCase);
        var created = new HashSet<Crate>();
        var updated = new HashSet<Crate>();
        int songsAdded = 0;
        var now = DateTime.UtcNow;

        foreach (var import in crates)
        {
            var name = import.Name.Trim();
            if (name.Length == 0) continue;
            if (!byName.TryGetValue(name, out var crate))
            {
                crate = await db.Crates.Include(c => c.CrateTracks).FirstOrDefaultAsync(c => c.Name == name);
                if (crate is null)
                {
                    crate = new Crate { Name = name, CreatedAt = now };
                    db.Crates.Add(crate);
                    created.Add(crate);
                }
                byName[name] = crate;
            }

            var present = crate.CrateTracks.Select(x => x.TrackId).ToHashSet();
            int nextPos = crate.CrateTracks.Select(x => (int?)x.Position).Max() + 1 ?? 0;
            foreach (var id in import.TrackIds)
            {
                if (!known.Contains(id) || !present.Add(id)) continue;
                crate.CrateTracks.Add(new CrateTrack { Crate = crate, TrackId = id, Position = nextPos++ });
                songsAdded++;
                if (!created.Contains(crate)) updated.Add(crate);
            }
        }

        await db.SaveChangesAsync();
        return new CrateImportOutcome(created.Count, updated.Count, songsAdded);
    }

    private Marker Add(SholtoDbContext db, Marker marker)
    {
        db.Markers.Add(marker);
        return marker;
    }
}
