using Sholto.App.Storage.Entities;
using Sholto.App.Storage.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.App.Storage.Tests.Fixtures;

namespace Sholto.App.Storage.Tests.Markers;

public class HotCueServiceTests : IAsyncLifetime
{
    private readonly TwoTrackDatabase _db = new();
    private HotCueService _service = null!;

    public async ValueTask InitializeAsync()
    {
        await _db.OpenAsync();
        _service = new HotCueService(_db.Factory);
    }

    public ValueTask DisposeAsync()
    {
        _db.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task A_cue_name_is_kept_and_a_null_name_stays_null()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(0, 4, CueColour.Red, "Drop"));
        await _service.SetAsync(_db.TrackA, new HotCue(1, 8, CueColour.Blue));
        Assert.Equal([new HotCue(0, 4, CueColour.Red, "Drop"), new HotCue(1, 8, CueColour.Blue)], await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task The_trigger_mode_defaults_to_Play_and_a_changed_mode_persists_across_reload()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(0, 4, CueColour.Red));
        Assert.Equal(HotCueTriggerMode.Play, Assert.Single(await _service.ListAsync(_db.TrackA)).Mode);

        await _service.SetAsync(_db.TrackA, new HotCue(0, 4, CueColour.Red, null, HotCueTriggerMode.Hold));
        var reopened = new HotCueService(_db.Factory);
        Assert.Equal(HotCueTriggerMode.Hold, Assert.Single(await reopened.ListAsync(_db.TrackA)).Mode);
    }

    [Fact]
    public async Task Set_then_list_returns_the_cue()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(3, 12.5, CueColour.Green));
        Assert.Equal([new HotCue(3, 12.5, CueColour.Green)], await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task Set_on_an_occupied_pad_replaces_it()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(3, 12.5, CueColour.Green));
        await _service.SetAsync(_db.TrackA, new HotCue(3, 20, CueColour.Red));
        Assert.Equal([new HotCue(3, 20, CueColour.Red)], await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task Delete_removes_only_that_pad()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(1, 5, CueColour.Pink));
        await _service.SetAsync(_db.TrackA, new HotCue(3, 12.5, CueColour.Green));
        await _service.DeleteAsync(_db.TrackA, 3);
        Assert.Equal([new HotCue(1, 5, CueColour.Pink)], await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task Delete_of_an_absent_pad_does_nothing()
    {
        await _service.DeleteAsync(_db.TrackA, 6);
        Assert.Empty(await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task Hot_cues_are_listed_in_pad_order()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(5, 1, CueColour.Blue));
        await _service.SetAsync(_db.TrackA, new HotCue(2, 9, CueColour.Aqua));
        Assert.Equal([2, 5], (await _service.ListAsync(_db.TrackA)).Select(c => c.Pad));
    }

    [Fact]
    public async Task Hot_cues_do_not_leak_across_tracks()
    {
        await _service.SetAsync(_db.TrackA, new HotCue(3, 12.5, CueColour.Green));
        Assert.Empty(await _service.ListAsync(_db.TrackB));
        await _service.DeleteAsync(_db.TrackB, 3);
        Assert.Single(await _service.ListAsync(_db.TrackA));
    }

    [Fact]
    public async Task Memory_markers_are_not_listed_as_hot_cues()
    {
        await new SqliteMemoryPointStore(_db.Factory).AddAsync(_db.TrackA, 7.0, null, CueColour.Red);
        Assert.Empty(await _service.ListAsync(_db.TrackA));
    }
}
