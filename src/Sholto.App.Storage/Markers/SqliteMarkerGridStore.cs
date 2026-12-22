using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Database;

namespace Sholto.App.Storage.Markers;

internal sealed class SqliteMarkerGridStore(IDbContextFactory<SholtoDbContext> factory) : IMarkerGridStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    /// <summary>Move every marker of the track, all kinds, both ends, in one save.</summary>
    public async Task RemapAsync(Guid trackId, Func<double, double> map, Func<double, double, double> mapEnd)
    {
        await using var db = _factory.CreateDbContext();
        var rows = await db.Markers.Where(m => m.TrackId == trackId).ToListAsync();
        if (rows.Count == 0) return;
        foreach (var m in rows)
        {
            if (m.EndSecs is { } end) m.EndSecs = mapEnd(m.PositionSecs, end);
            m.PositionSecs = map(m.PositionSecs);
        }
        await db.SaveChangesAsync();
    }
}
