using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Storage.Markers;

/// <summary>CRUD for a track's memory cues and saved loops. Short-lived contexts per call.</summary>
internal sealed class SqliteMemoryPointStore(IDbContextFactory<SholtoDbContext> factory) : IMemoryPointStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    /// <summary>The track's memory cues and saved loops, earliest start first.</summary>
    public async Task<IReadOnlyList<MemoryPoint>> ListAsync(Guid trackId)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.Markers
            .AsNoTracking()
            .Where(m => m.TrackId == trackId && (m.Kind == MarkerKind.Memory || m.Kind == MarkerKind.Loop))
            .OrderBy(m => m.PositionSecs)
            .ThenBy(m => m.Id)
            .ToListAsync();
        return rows.Select(ToPoint).ToList();
    }

    /// <summary>Save a memory cue, or a saved loop when <paramref name="endSec"/> is given.</summary>
    public async Task<MemoryPoint> AddAsync(Guid trackId, double startSec, double? endSec, CueColour colour)
    {
        await using var db = _factory.CreateDbContext();
        var m = new Marker
        {
            TrackId = trackId,
            PositionSecs = startSec,
            EndSecs = endSec,
            Kind = endSec is null ? MarkerKind.Memory : MarkerKind.Loop,
            Colour = (int)colour,
            CreatedAt = DateTime.UtcNow,
        };
        db.Markers.Add(m);
        await db.SaveChangesAsync();
        return ToPoint(m);
    }

    /// <summary>Rewrite a memory point of this track; activating a loop deactivates the track's others.</summary>
    public async Task UpdateAsync(Guid trackId, MemoryPoint point)
    {
        await using var db = _factory.CreateDbContext();
        var m = await FindMemoryPointAsync(db, trackId, point.Id);
        if (m is null) return;
        m.PositionSecs = point.StartSec;
        m.EndSecs = point.EndSec;
        m.Kind = point.EndSec is null ? MarkerKind.Memory : MarkerKind.Loop;
        m.Colour = (int)point.Colour;
        m.Label = point.Name;
        m.IsActiveLoop = point.IsActiveLoop && m.Kind == MarkerKind.Loop;   // only a saved loop can be active
        if (m.IsActiveLoop)
        {
            var others = await db.Markers
                .Where(o => o.TrackId == trackId && o.Id != point.Id && o.IsActiveLoop)
                .ToListAsync();
            foreach (var o in others) o.IsActiveLoop = false;
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Delete a memory point of this track; ids of other tracks or other kinds are ignored.</summary>
    public async Task DeleteAsync(Guid trackId, int id)
    {
        await using var db = _factory.CreateDbContext();
        var m = await FindMemoryPointAsync(db, trackId, id);
        if (m is null) return;
        db.Markers.Remove(m);
        await db.SaveChangesAsync();
    }

    private Task<Marker?> FindMemoryPointAsync(SholtoDbContext db, Guid trackId, int id) =>
        db.Markers.FirstOrDefaultAsync(m => m.Id == id && m.TrackId == trackId
            && (m.Kind == MarkerKind.Memory || m.Kind == MarkerKind.Loop));

    private MemoryPoint ToPoint(Marker m) => new(
        m.Id, m.PositionSecs, m.Kind == MarkerKind.Loop ? m.EndSecs : null,
        m.Colour is { } c ? (CueColour)c : DefaultColour(m.Kind), m.Label, m.Kind == MarkerKind.Loop && m.IsActiveLoop);

    // Rows saved before colours applied to every kind (old M markers) read in the default colour of their kind.
    private CueColour DefaultColour(MarkerKind kind) => kind == MarkerKind.Loop ? CueColour.Orange : CueColour.Red;
}
