using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Database;

namespace Sholto.App.Storage.Markers;

internal sealed class SqliteMarkerGridStore(IDbContextFactory<SholtoDbContext> factory) : IMarkerGridStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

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
}
