using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.Markers;
using Sholto.App.Storage;
using Sholto.App.Storage.Entities;
using Sholto.Data;

namespace Sholto.App.Storage.Tests;

public class MemoryPointStoreTests : IAsyncLifetime
{
    private readonly TempSqliteDatabase _db = new();
    private IDbContextFactory<SholtoDbContext> _factory = null!;
    private IMemoryPointStore _store = null!;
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

    private async Task AddRowAsync(Guid track, MarkerKind kind, double start, double? end = null, int? colour = null, int? slot = null)
    {
        await using var db = _factory.CreateDbContext();
        db.Markers.Add(new Marker
        {
            TrackId = track, Kind = kind, PositionSecs = start, EndSecs = end, Colour = colour, Slot = slot,
            CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task ListReturnsCuesAndLoopsSortedNotHotCues()
    {
        await AddRowAsync(_trackA, MarkerKind.Memory, 30, colour: (int)CueColour.Blue);
        await AddRowAsync(_trackA, MarkerKind.Loop, 10, 12, (int)CueColour.Green);
        await AddRowAsync(_trackA, MarkerKind.Hot, 5, colour: (int)CueColour.Pink, slot: 0);
        await AddRowAsync(_trackA, MarkerKind.Cue, 1);

        var points = await _store.ListAsync(_trackA);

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
        await AddRowAsync(_trackA, MarkerKind.Memory, 7);
        var point = Assert.Single(await _store.ListAsync(_trackA));
        Assert.Equal(CueColour.Red, point.Colour);
        Assert.Null(point.Name);
        Assert.False(point.IsActiveLoop);
    }

    [Fact]
    public async Task LegacyLoopRowReadsAsOrange()
    {
        await AddRowAsync(_trackA, MarkerKind.Loop, 7, 9);
        Assert.Equal(CueColour.Orange, Assert.Single(await _store.ListAsync(_trackA)).Colour);
    }

    [Fact]
    public async Task AddCueHasNoEnd()
    {
        var added = await _store.AddAsync(_trackA, 4.5, null, CueColour.Yellow);
        Assert.Equal(new MemoryPoint(added.Id, 4.5, null, CueColour.Yellow, null, false), added);
        Assert.Equal([added], await _store.ListAsync(_trackA));
    }

    [Fact]
    public async Task AddLoopThenUpdateNameColourActive()
    {
        var added = await _store.AddAsync(_trackA, 10, 12, CueColour.Orange);
        Assert.True(added.IsLoop);

        var changed = new MemoryPoint(added.Id, 10.5, 14.25, CueColour.Purple, "Drop", true);
        await _store.UpdateAsync(_trackA, changed);

        Assert.Equal([changed], await _store.ListAsync(_trackA));
    }

    [Fact]
    public async Task UpdateCanClearTheName()
    {
        var added = await _store.AddAsync(_trackA, 3, null, CueColour.Red);
        await _store.UpdateAsync(_trackA, added with { Name = "Vox" });
        await _store.UpdateAsync(_trackA, added with { Name = null });
        Assert.Null(Assert.Single(await _store.ListAsync(_trackA)).Name);
    }

    [Fact]
    public async Task ActivatingOneLoopDeactivatesTheOther()
    {
        var first = await _store.AddAsync(_trackA, 10, 12, CueColour.Orange);
        var second = await _store.AddAsync(_trackA, 20, 22, CueColour.Orange);
        var otherTrack = await _store.AddAsync(_trackB, 5, 6, CueColour.Orange);
        await _store.UpdateAsync(_trackA, first with { IsActiveLoop = true });
        await _store.UpdateAsync(_trackB, otherTrack with { IsActiveLoop = true });

        await _store.UpdateAsync(_trackA, second with { IsActiveLoop = true });

        var points = await _store.ListAsync(_trackA);
        Assert.False(points.Single(p => p.Id == first.Id).IsActiveLoop);
        Assert.True(points.Single(p => p.Id == second.Id).IsActiveLoop);
        Assert.True(Assert.Single(await _store.ListAsync(_trackB)).IsActiveLoop);
    }

    [Fact]
    public async Task UpdateOfAnotherTracksIdDoesNothing()
    {
        var onB = await _store.AddAsync(_trackB, 8, null, CueColour.Red);

        await _store.UpdateAsync(_trackA, onB with { StartSec = 99, Name = "Stolen" });

        Assert.Equal([onB], await _store.ListAsync(_trackB));
        Assert.Empty(await _store.ListAsync(_trackA));
    }

    [Fact]
    public async Task UpdateOfAHotCueIdDoesNothing()
    {
        await AddRowAsync(_trackA, MarkerKind.Hot, 5, colour: (int)CueColour.Pink, slot: 2);
        int hotId;
        await using (var db = _factory.CreateDbContext()) hotId = db.Markers.Single().Id;

        await _store.UpdateAsync(_trackA, new MemoryPoint(hotId, 50, null, CueColour.Red, "x", false));
        await _store.DeleteAsync(_trackA, hotId);

        await using var check = _factory.CreateDbContext();
        var hot = check.Markers.Single();
        Assert.Equal(5, hot.PositionSecs);
        Assert.Equal(MarkerKind.Hot, hot.Kind);
    }

    [Fact]
    public async Task DeleteRemovesOnlyThatPoint()
    {
        var keep = await _store.AddAsync(_trackA, 1, null, CueColour.Red);
        var gone = await _store.AddAsync(_trackA, 2, 3, CueColour.Orange);

        await _store.DeleteAsync(_trackA, gone.Id);

        Assert.Equal([keep], await _store.ListAsync(_trackA));
    }

    [Fact]
    public async Task DeleteOfAnotherTracksIdDoesNothing()
    {
        var onB = await _store.AddAsync(_trackB, 8, null, CueColour.Red);
        await _store.DeleteAsync(_trackA, onB.Id);
        Assert.Equal([onB], await _store.ListAsync(_trackB));
    }
}
