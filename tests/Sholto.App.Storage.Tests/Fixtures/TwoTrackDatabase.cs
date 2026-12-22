using Microsoft.EntityFrameworkCore;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage.Tests.Fixtures;

/// <summary>A migrated temporary database holding two tracks, for the tests of the per-track marker stores.</summary>
internal sealed class TwoTrackDatabase : IDisposable
{
    private readonly TempSqliteDatabase _db = new();

    public IDbContextFactory<SholtoDbContext> Factory { get; private set; } = null!;
    public Guid TrackA { get; private set; }
    public Guid TrackB { get; private set; }

    public async Task OpenAsync()
    {
        Factory = await new ContextCapturingStorage().OpenAsync(_db.Path);
        await using var db = Factory.CreateDbContext();
        var a = new Track { Path = "/a.flac", Title = "A", Artist = "A" };
        var b = new Track { Path = "/b.flac", Title = "B", Artist = "B" };
        db.Tracks.AddRange(a, b);
        await db.SaveChangesAsync();
        TrackA = a.Id;
        TrackB = b.Id;
    }

    /// <summary>Writes a marker row directly, past the stores under test.</summary>
    public async Task AddRowAsync(Guid track, MarkerKind kind, double start, double? end = null, int? colour = null, int? slot = null)
    {
        await using var db = Factory.CreateDbContext();
        db.Markers.Add(new Marker
        {
            TrackId = track, Kind = kind, PositionSecs = start, EndSecs = end, Colour = colour, Slot = slot,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    public void Dispose() => _db.Dispose();
}
