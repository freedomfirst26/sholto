using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage.Entities;
using Sholto.App.Storage.Markers;
using Sholto.App.Storage.Tests.Fixtures;

namespace Sholto.App.Storage.Tests.Markers;

public class MarkerGridRemapTests : IAsyncLifetime
{
    private readonly TwoTrackDatabase _db = new();
    private IMarkerGridStore _store = null!;

    public async ValueTask InitializeAsync()
    {
        await _db.OpenAsync();
        _store = new SqliteMarkerGridStore(_db.Factory);
    }

    public ValueTask DisposeAsync()
    {
        _db.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task<List<(MarkerKind Kind, double Start, double? End)>> RowsAsync(Guid track)
    {
        await using var db = _db.Factory.CreateDbContext();
        return (await db.Markers.AsNoTracking().Where(m => m.TrackId == track).ToListAsync())
            .OrderBy(m => m.PositionSecs)
            .Select(m => (m.Kind, m.PositionSecs, m.EndSecs))
            .ToList();
    }

    [Fact]
    public async Task RemapMovesEveryKindAndBothEnds()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Memory, 1);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Loop, 2, 3);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Hot, 4, slot: 0);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Cue, 5);

        await _store.RemapAsync(_db.TrackA, s => s + 1, (_, end) => end + 1);

        Assert.Equal(
            [(MarkerKind.Memory, 2.0, null), (MarkerKind.Loop, 3.0, 4.0), (MarkerKind.Hot, 5.0, null), (MarkerKind.Cue, 6.0, null)],
            await RowsAsync(_db.TrackA));
    }

    [Fact]
    public async Task RemapGivesTheEndTheOldStart()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Loop, 2, 3);

        await _store.RemapAsync(_db.TrackA, s => s + 10, (start, end) => start * 100 + end);

        Assert.Equal([(MarkerKind.Loop, 12.0, 203.0)], await RowsAsync(_db.TrackA));
    }

    [Fact]
    public async Task RemapLeavesOtherTracksAlone()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Memory, 1);
        await _db.AddRowAsync(_db.TrackB, MarkerKind.Memory, 1);

        await _store.RemapAsync(_db.TrackA, s => s * 2, (_, end) => end * 2);

        Assert.Equal([(MarkerKind.Memory, 1.0, null)], await RowsAsync(_db.TrackB));
    }

    [Fact]
    public async Task RemapOfATrackWithNoMarkersDoesNothing()
    {
        await _store.RemapAsync(_db.TrackA, s => s + 1, (_, end) => end + 1);
        Assert.Empty(await RowsAsync(_db.TrackA));
    }
}
