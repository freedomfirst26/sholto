using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Entities;
using Sholto.Data;

namespace Sholto.App.Storage;

/// <summary>CRUD for <see cref="Marker"/>s (Rekordbox-style memory cues and saved loops) and their
/// cross-deck <see cref="MarkerLink"/>s, plus the grid remap that moves every marker of a track.
/// Short-lived contexts per call.</summary>
internal sealed class MarkerService(IDbContextFactory<SholtoDbContext> factory)
    : IMarkerService, IMemoryPointStore, IMarkerGridStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    /// <summary>Drop a marker on a track at a position; returns its id.</summary>
    public async Task<int> AddAsync(Guid trackId, double positionSecs,
        MarkerKind kind = MarkerKind.Memory, string? label = null)
    {
        await using var db = _factory.CreateDbContext();
        var m = new Marker
        {
            TrackId = trackId,
            PositionSecs = positionSecs,
            Kind = kind,
            Label = label,
            CreatedAt = DateTime.UtcNow,
        };
        db.Markers.Add(m);
        await db.SaveChangesAsync();
        return m.Id;
    }

    /// <summary>Markers on a track, earliest position first.</summary>
    public async Task<IReadOnlyList<Marker>> ListForTrackAsync(Guid trackId)
    {
        await using var db = _factory.CreateDbContext();
        return await db.Markers
            .AsNoTracking()
            .Where(m => m.TrackId == trackId)
            .OrderBy(m => m.PositionSecs)
            .ToListAsync();
    }

    Task<int> IMarkerService.AddAsync(Guid trackId, double positionSec) =>
        AddAsync(trackId, positionSec, MarkerKind.Memory, null);

    /// <summary>Marker positions in seconds on a track, earliest first.</summary>
    public async Task<IReadOnlyList<double>> ListPositionsAsync(Guid trackId)
    {
        await using var db = _factory.CreateDbContext();
        return await db.Markers
            .AsNoTracking()
            .Where(m => m.TrackId == trackId && m.Kind != MarkerKind.Cue)   // the cue point has its own marker
            .OrderBy(m => m.PositionSecs)
            .Select(m => m.PositionSecs)
            .ToListAsync();
    }

    public async Task RemoveAsync(int markerId)
    {
        await using var db = _factory.CreateDbContext();
        var m = await db.Markers.FindAsync(markerId);
        if (m is null) return;
        db.Markers.Remove(m);
        await db.SaveChangesAsync();
    }

    /// <summary>Link an OUT marker to an IN marker with a transition; returns link id.</summary>
    public async Task<int> LinkAsync(int fromMarkerId, int toMarkerId,
        TransitionType transition = TransitionType.Crossfade, double amount = 16)
    {
        await using var db = _factory.CreateDbContext();
        var link = new MarkerLink
        {
            FromMarkerId = fromMarkerId,
            ToMarkerId = toMarkerId,
            Transition = transition,
            Amount = amount,
            CreatedAt = DateTime.UtcNow,
        };
        db.MarkerLinks.Add(link);
        await db.SaveChangesAsync();
        return link.Id;
    }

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

    /// <summary>Move every marker of the track, all kinds, both ends, in one save.</summary>
    public async Task RemapAsync(Guid trackId, Func<double, double> map)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.Markers.Where(m => m.TrackId == trackId).ToListAsync();
        if (rows.Count == 0) return;
        foreach (var m in rows)
        {
            m.PositionSecs = map(m.PositionSecs);
            if (m.EndSecs is { } end) m.EndSecs = map(end);
        }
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
