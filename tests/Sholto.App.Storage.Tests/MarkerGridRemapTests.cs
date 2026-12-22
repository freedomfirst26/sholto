using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage;
using Sholto.App.Storage.Entities;

namespace Sholto.App.Storage.Tests;

public class MarkerGridRemapTests : IAsyncLifetime
{
    private readonly TempSqliteDatabase _db = new();
    private IDbContextFactory<SholtoDbContext> _factory = null!;
    private IMarkerGridStore _store = null!;
    private Guid _trackA;
    private Guid _trackB;

    public async ValueTask InitializeAsync()
    {
        _factory = await new ContextCapturingStorage().OpenAsync(_db.Path);
        _store = new MarkerService(_factory);
        await using var db = _factory.CreateDbContext();
        var a = new Track { Path = "/a.flac", Title = "A", Artist = "A" };
        var b = new Track { Path = "/b.flac", Title = "B", Artist = "B" };
        db.Tracks.AddRange(a, b);
        await db.SaveChangesAsync();
        _trackA = a.Id;
        _trackB = b.Id;
    }

    public ValueTask DisposeAsync()
    {
        _db.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task AddRowAsync(Guid track, MarkerKind kind, double start, double? end = null, int? slot = null)
    {
        await using var db = _factory.CreateDbContext();
        db.Markers.Add(new Marker { TrackId = track, Kind = kind, PositionSecs = start, EndSecs = end, Slot = slot, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
    }

    private async Task<List<(MarkerKind Kind, double Start, double? End)>> RowsAsync(Guid track)
    {
        await using var db = _factory.CreateDbContext();
        return (await db.Markers.AsNoTracking().Where(m => m.TrackId == track).ToListAsync())
            .OrderBy(m => m.PositionSecs)
            .Select(m => (m.Kind, m.PositionSecs, m.EndSecs))
            .ToList();
    }

    [Fact]
    public async Task RemapMovesEveryKindAndBothEnds()
    {
        await AddRowAsync(_trackA, MarkerKind.Memory, 1);
        await AddRowAsync(_trackA, MarkerKind.Loop, 2, 3);
        await AddRowAsync(_trackA, MarkerKind.Hot, 4, slot: 0);
        await AddRowAsync(_trackA, MarkerKind.Cue, 5);

        await _store.RemapAsync(_trackA, s => s + 1);

        Assert.Equal(
            [(MarkerKind.Memory, 2.0, null), (MarkerKind.Loop, 3.0, 4.0), (MarkerKind.Hot, 5.0, null), (MarkerKind.Cue, 6.0, null)],
            await RowsAsync(_trackA));
    }

    [Fact]
    public async Task RemapLeavesOtherTracksAlone()
    {
        await AddRowAsync(_trackA, MarkerKind.Memory, 1);
        await AddRowAsync(_trackB, MarkerKind.Memory, 1);

        await _store.RemapAsync(_trackA, s => s * 2);

        Assert.Equal([(MarkerKind.Memory, 1.0, null)], await RowsAsync(_trackB));
    }

    [Fact]
    public async Task RemapOfATrackWithNoMarkersDoesNothing()
    {
        await _store.RemapAsync(_trackA, s => s + 1);
        Assert.Empty(await RowsAsync(_trackA));
    }
}
