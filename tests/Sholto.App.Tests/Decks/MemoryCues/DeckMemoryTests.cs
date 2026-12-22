using Sholto.App.Decks.MemoryCues;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Decks.MemoryCues;

/// <summary>Memory cues and saved loops of a deck through real sessions: list, save (MEMORY), call, delete, edit.</summary>
public class DeckMemoryTests
{
    private readonly MemoryRig _rig = new();

    [Fact]
    public void LoadListsSavedPoints()
    {
        _rig.Seed(MemoryRig.Alpha, 30);
        _rig.Seed(MemoryRig.Alpha, 10, 12);

        _rig.Load(MemoryRig.Alpha);

        Assert.Equal([10.0, 30.0], _rig.Latest.Select(p => p.StartSec));
        Assert.Equal(12.0, _rig.Latest[0].EndSec);
        Assert.Equal([30.0], _rig.Deck1.MarkerSecs);   // the marker overlay keeps the memory cues
    }

    [Fact]
    public void Loading_another_track_clears_the_list()
    {
        _rig.Seed(MemoryRig.Alpha, 30);
        _rig.Load(MemoryRig.Alpha);

        _rig.Deck1.BeginLoad(MemoryRig.Bravo);

        Assert.Empty(_rig.Latest);
    }

    [Fact]
    public void SaveNotLooping_SavesSnappedRedCue()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 10.1);

        _rig.Memory.Save(0);

        var point = Assert.Single(_rig.Stored(MemoryRig.Alpha));
        Assert.Equal(10.0, point.StartSec, 6);
        Assert.Null(point.EndSec);
        Assert.Equal(CueColour.Red, point.Colour);
        Assert.Equal(point, Assert.Single(_rig.Latest));   // the store's id replaced the provisional one
        Assert.Equal([new MarkerAdded(0, 10.0, false)], _rig.Added.Received);
    }

    [Fact]
    public void SaveWhileLooping_SavesOrangeLoop()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 11);
        _rig.RunLoop(10, 12);

        _rig.Memory.Save(0);

        var point = Assert.Single(_rig.Stored(MemoryRig.Alpha));
        Assert.Equal(10.0, point.StartSec, 6);
        Assert.Equal(12.0, point.EndSec!.Value, 6);
        Assert.Equal(CueColour.Orange, point.Colour);
        Assert.True(Assert.Single(_rig.Added.Received).IsLoop);
    }

    [Fact]
    public void SaveTwiceSameSpot_NoDuplicate()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 10.1);

        _rig.Memory.Save(0);
        _rig.Park(10.02);
        _rig.Memory.Save(0);

        Assert.Single(_rig.Stored(MemoryRig.Alpha));
        Assert.Single(_rig.Latest);
        Assert.Single(_rig.Added.Received);
    }

    [Fact]
    public void SaveTwiceSameSpot_WhileTheFirstWriteIsInFlight_NoDuplicate()
    {
        var store = new GatedMemoryPointStore();
        var rig = new MemoryRig(store);
        rig.Load(MemoryRig.Alpha, playheadSec: 10.1);
        store.HoldWrites = true;

        rig.Memory.Save(0);
        rig.Memory.Save(0);
        store.ReleaseWrites();

        Assert.Single(rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public void SameLoopTwice_NoDuplicate()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 11);
        _rig.RunLoop(10, 12);

        _rig.Memory.Save(0);
        _rig.Memory.Save(0);

        Assert.Single(_rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public void TrackChangedDuringSave_PointLandsOnOldTrackOnly()
    {
        var store = new GatedMemoryPointStore();
        var rig = new MemoryRig(store);
        rig.Load(MemoryRig.Alpha, playheadSec: 10);
        store.HoldWrites = true;

        rig.Memory.Save(0);
        rig.Load(MemoryRig.Bravo);
        store.ReleaseWrites();

        Assert.Empty(rig.Latest);
        Assert.Empty(rig.Memory.PointsOf(0));
        Assert.Equal(10.0, Assert.Single(rig.Stored(MemoryRig.Alpha)).StartSec, 6);
        Assert.Empty(rig.Stored(MemoryRig.Bravo));
    }

    [Fact]
    public void Edit_of_a_point_whose_save_is_in_flight_reaches_the_store_under_its_real_id()
    {
        var store = new GatedMemoryPointStore();
        var rig = new MemoryRig(store);
        rig.Load(MemoryRig.Alpha, playheadSec: 10);
        store.HoldWrites = true;
        rig.Memory.Save(0);
        var provisional = Assert.Single(rig.Latest);

        rig.Memory.Update(0, provisional with { Name = "Drop" });
        store.ReleaseWrites();

        var stored = Assert.Single(rig.Stored(MemoryRig.Alpha));
        Assert.Equal("Drop", stored.Name);
        Assert.Equal(stored, Assert.Single(rig.Latest));
    }

    [Theory]
    [InlineData(10.02, CallDirection.Next)]     // skips the point under the playhead
    [InlineData(25, CallDirection.Previous)]    // the last point behind
    public void Call_GoesToTheNearestPointInItsDirection(double playheadSec, CallDirection direction)
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec);

        _rig.Memory.Call(0, direction);

        Assert.Equal(20.0, _rig.Deck1.PlaybackSeconds, 3);
    }

    [Theory]
    [InlineData(10.01, CallDirection.Previous)]   // at the first point
    [InlineData(30, CallDirection.Next)]          // after the last point: no wrap
    public void Call_WithNoPointInItsDirection_DoesNothing(double playheadSec, CallDirection direction)
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec);

        _rig.Memory.Call(0, direction);

        Assert.Empty(_rig.Transport.Seeks);
    }

    [Fact]
    public void CallSavedLoop_SeeksAndEngages()
    {
        _rig.Seed(MemoryRig.Alpha, 10, 12);
        _rig.Load(MemoryRig.Alpha, playheadSec: 5);

        _rig.Memory.Call(0, CallDirection.Next);

        Assert.Equal((10.0, 12.0, (double?)4), Assert.Single(_rig.Looping.Engages));
        Assert.Equal(10.0, _rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void CallWhilePaused_StaysPaused()
    {
        _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec: 5);

        _rig.Memory.Call(0, CallDirection.Next);

        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(0, _rig.Transport.TogglePlayCalls);
    }

    [Fact]
    public void CallPoint_ById_Seeks()
    {
        var point = _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec: 5);

        _rig.Memory.CallPoint(0, point.Id);

        Assert.Equal(20.0, _rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void DeleteCalled_PrefersRunningSavedLoop()
    {
        var loop = _rig.Seed(MemoryRig.Alpha, 10, 12);
        var cue = _rig.Seed(MemoryRig.Alpha, 30);
        _rig.Load(MemoryRig.Alpha, playheadSec: 5);
        _rig.Memory.CallPoint(0, cue.Id);   // called last, but the running loop wins
        _rig.RunLoop(10, 12);

        _rig.Memory.DeleteCalled(0);

        Assert.Equal([cue.Id], _rig.Stored(MemoryRig.Alpha).Select(p => p.Id));
        Assert.DoesNotContain(_rig.Latest, p => p.Id == loop.Id);
    }

    [Fact]
    public void DeleteCalled_ThenLastCalled()
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        var called = _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec: 15);
        _rig.Memory.Call(0, CallDirection.Next);
        _rig.Park(25);   // the deck played on past it

        _rig.Memory.DeleteCalled(0);

        Assert.DoesNotContain(_rig.Stored(MemoryRig.Alpha), p => p.Id == called.Id);
        Assert.Single(_rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public void DeleteCalled_PointAtThePlayhead()
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Load(MemoryRig.Alpha, playheadSec: 10.03);

        _rig.Memory.DeleteCalled(0);

        Assert.Empty(_rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public void DeleteCalled_NothingCalled_DoesNothing()
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Load(MemoryRig.Alpha, playheadSec: 15);

        _rig.Memory.DeleteCalled(0);

        Assert.Single(_rig.Stored(MemoryRig.Alpha));
        Assert.Single(_rig.Latest);
    }

    [Fact]
    public void UpdateActive_ClearsOtherActiveInMemory()
    {
        var first = _rig.Seed(MemoryRig.Alpha, 10, 12, active: true);
        var second = _rig.Seed(MemoryRig.Alpha, 20, 22);
        _rig.Load(MemoryRig.Alpha);

        _rig.Memory.Update(0, second with { IsActiveLoop = true });

        Assert.Equal([second.Id], _rig.Latest.Where(p => p.IsActiveLoop).Select(p => p.Id));
        Assert.Equal([second.Id], _rig.Stored(MemoryRig.Alpha).Where(p => p.IsActiveLoop).Select(p => p.Id));
        Assert.False(_rig.Latest.Single(p => p.Id == first.Id).IsActiveLoop);
    }

    [Fact]
    public void UpdateMovedLoopEndBeforeStart_Refused()
    {
        var loop = _rig.Seed(MemoryRig.Alpha, 10, 12);
        _rig.Load(MemoryRig.Alpha);
        var before = _rig.Latest;

        _rig.Memory.Update(0, loop with { EndSec = 9.0 });

        Assert.Same(before, _rig.Latest);
        Assert.Equal(12.0, _rig.Stored(MemoryRig.Alpha).Single().EndSec);
    }

    [Fact]
    public void UpdateMovedStart_IsSnapped_AndRenameKeepsPosition()
    {
        var cue = _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Load(MemoryRig.Alpha);

        _rig.Memory.Update(0, cue with { StartSec = 14.1, Name = "Drop", Colour = CueColour.Blue });

        var stored = Assert.Single(_rig.Stored(MemoryRig.Alpha));
        Assert.Equal(14.0, stored.StartSec, 6);
        Assert.Equal("Drop", stored.Name);
        Assert.Equal(CueColour.Blue, stored.Colour);
    }

    [Fact]
    public void Delete_ById_RemovesIt()
    {
        var cue = _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Load(MemoryRig.Alpha);

        _rig.Memory.Delete(0, cue.Id);

        Assert.Empty(_rig.Latest);
        Assert.Empty(_rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public async Task Reload_ReadsTheStoreAgain()
    {
        _rig.Load(MemoryRig.Alpha);
        _rig.Seed(MemoryRig.Alpha, 40);

        await _rig.Memory.ReloadAsync(0);

        Assert.Equal(40.0, Assert.Single(_rig.Latest).StartSec);
    }

    [Fact]
    public void A_cue_saved_before_an_earlier_one_is_listed_and_called_in_track_order()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 60);
        _rig.Memory.Save(0);
        _rig.Park(30);
        _rig.Memory.Save(0);
        _rig.Park(0);

        _rig.Memory.Call(0, CallDirection.Next);

        Assert.Equal(30.0, _rig.Deck1.PlaybackSeconds, 3);
        Assert.Equal([30.0, 60.0], _rig.Latest.Select(p => p.StartSec));
    }
}
