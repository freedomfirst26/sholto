using Sholto.App.Library.Markers;
using Sholto.App.Storage.Entities;
using Sholto.App.Storage.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.App.Storage.Tests.Fixtures;

namespace Sholto.App.Storage.Tests;

public class MemoryPointStoreTests : IAsyncLifetime
{
    private readonly TwoTrackDatabase _db = new();
    private IMemoryPointStore _store = null!;

    public async ValueTask InitializeAsync()
    {
        await _db.OpenAsync();
        _store = new SqliteMemoryPointStore(_db.Factory);
    }

    public ValueTask DisposeAsync()
    {
        _db.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task ListReturnsCuesAndLoopsSortedNotHotCues()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Memory, 30, colour: (int)CueColour.Blue);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Loop, 10, 12, (int)CueColour.Green);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Hot, 5, colour: (int)CueColour.Pink, slot: 0);
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Cue, 1);

        var points = await _store.ListAsync(_db.TrackA);

        Assert.Equal(2, points.Count);
        Assert.Equal(10, points[0].StartSec);
        Assert.Equal(12, points[0].EndSec);
        Assert.True(points[0].IsLoop);
        Assert.Equal(30, points[1].StartSec);
        Assert.False(points[1].IsLoop);
    }

    [Fact]
    public async Task LegacyMemoryRowReadsAsRed()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Memory, 7);
        var point = Assert.Single(await _store.ListAsync(_db.TrackA));
        Assert.Equal(CueColour.Red, point.Colour);
        Assert.Null(point.Name);
        Assert.False(point.IsActiveLoop);
    }

    [Fact]
    public async Task LegacyLoopRowReadsAsOrange()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Loop, 7, 9);
        Assert.Equal(CueColour.Orange, Assert.Single(await _store.ListAsync(_db.TrackA)).Colour);
    }

    [Fact]
    public async Task AddCueHasNoEnd()
    {
        var added = await _store.AddAsync(_db.TrackA, 4.5, null, CueColour.Yellow);
        Assert.Equal(new MemoryPoint(added.Id, 4.5, null, CueColour.Yellow, null, false), added);
        Assert.Equal([added], await _store.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task AddLoopThenUpdateNameColourActive()
    {
        var added = await _store.AddAsync(_db.TrackA, 10, 12, CueColour.Orange);
        Assert.True(added.IsLoop);

        var changed = new MemoryPoint(added.Id, 10.5, 14.25, CueColour.Purple, "Drop", true);
        await _store.UpdateAsync(_db.TrackA, changed);

        Assert.Equal([changed], await _store.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task UpdateCanClearTheName()
    {
        var added = await _store.AddAsync(_db.TrackA, 3, null, CueColour.Red);
        await _store.UpdateAsync(_db.TrackA, added with { Name = "Vox" });
        await _store.UpdateAsync(_db.TrackA, added with { Name = null });
        Assert.Null(Assert.Single(await _store.ListAsync(_db.TrackA)).Name);
    }

    [Fact]
    public async Task ActivatingOneLoopDeactivatesTheOther()
    {
        var first = await _store.AddAsync(_db.TrackA, 10, 12, CueColour.Orange);
        var second = await _store.AddAsync(_db.TrackA, 20, 22, CueColour.Orange);
        var otherTrack = await _store.AddAsync(_db.TrackB, 5, 6, CueColour.Orange);
        await _store.UpdateAsync(_db.TrackA, first with { IsActiveLoop = true });
        await _store.UpdateAsync(_db.TrackB, otherTrack with { IsActiveLoop = true });

        await _store.UpdateAsync(_db.TrackA, second with { IsActiveLoop = true });

        var points = await _store.ListAsync(_db.TrackA);
        Assert.False(points.Single(p => p.Id == first.Id).IsActiveLoop);
        Assert.True(points.Single(p => p.Id == second.Id).IsActiveLoop);
        Assert.True(Assert.Single(await _store.ListAsync(_db.TrackB)).IsActiveLoop);
    }

    [Fact]
    public async Task UpdateOfAnotherTracksIdDoesNothing()
    {
        var onB = await _store.AddAsync(_db.TrackB, 8, null, CueColour.Red);

        await _store.UpdateAsync(_db.TrackA, onB with { StartSec = 99, Name = "Stolen" });

        Assert.Equal([onB], await _store.ListAsync(_db.TrackB));
        Assert.Empty(await _store.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task UpdateOfAHotCueIdDoesNothing()
    {
        await _db.AddRowAsync(_db.TrackA, MarkerKind.Hot, 5, colour: (int)CueColour.Pink, slot: 2);
        int hotId;
        await using (var db = _db.Factory.CreateDbContext()) hotId = db.Markers.Single().Id;

        await _store.UpdateAsync(_db.TrackA, new MemoryPoint(hotId, 50, null, CueColour.Red, "x", false));
        await _store.DeleteAsync(_db.TrackA, hotId);

        await using var check = _db.Factory.CreateDbContext();
        var hot = check.Markers.Single();
        Assert.Equal(5, hot.PositionSecs);
        Assert.Equal(MarkerKind.Hot, hot.Kind);
    }

    [Fact]
    public async Task DeleteRemovesOnlyThatPoint()
    {
        var keep = await _store.AddAsync(_db.TrackA, 1, null, CueColour.Red);
        var gone = await _store.AddAsync(_db.TrackA, 2, 3, CueColour.Orange);

        await _store.DeleteAsync(_db.TrackA, gone.Id);

        Assert.Equal([keep], await _store.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task DeleteOfAnotherTracksIdDoesNothing()
    {
        var onB = await _store.AddAsync(_db.TrackB, 8, null, CueColour.Red);
        await _store.DeleteAsync(_db.TrackA, onB.Id);
        Assert.Equal([onB], await _store.ListAsync(_db.TrackB));
    }
}
