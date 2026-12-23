using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Decks.MemoryCues;

/// <summary>The memory commands reach the deck memory, and CUE/LOOP CALL halves / doubles a running loop instead.</summary>
public class MemoryCommandHandlersTests
{
    private readonly MemoryRig _rig = new();
    private readonly MemoryCommandHandlers _handlers;
    private readonly Origin _origin = new("Test", "memory", "press");

    public MemoryCommandHandlersTests() =>
        _handlers = new MemoryCommandHandlers(new DeckPair(_rig.Deck1, _rig.Deck2), _rig.Memory);

    [Fact]
    public void PressCueLoopCall_Looping_Halves()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 11);
        _rig.RunLoop(10, 12);

        _handlers.Handle(new PressCueLoopCall(0, CallDirection.Previous, _origin));

        Assert.Equal(["halve"], _rig.Looping.Calls);
        Assert.Empty(_rig.Transport.Seeks);
    }

    [Fact]
    public void PressCueLoopCall_Looping_Doubles()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 11);
        _rig.RunLoop(10, 12);

        _handlers.Handle(new PressCueLoopCall(0, CallDirection.Next, _origin));

        Assert.Equal(["double"], _rig.Looping.Calls);
    }

    [Fact]
    public void PressCueLoopCall_NotLooping_CallsPrevious()
    {
        _rig.Seed(MemoryRig.Alpha, 10);
        _rig.Load(MemoryRig.Alpha, playheadSec: 15);

        _handlers.Handle(new PressCueLoopCall(0, CallDirection.Previous, _origin));

        Assert.Empty(_rig.Looping.Calls);
        Assert.Equal(10.0, _rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void AddMarker_SavesAMemoryCue()
    {
        _rig.Load(MemoryRig.Alpha, playheadSec: 10);

        _handlers.Handle(new AddMarker(0, _origin));

        Assert.Single(_rig.Stored(MemoryRig.Alpha));
    }

    [Fact]
    public void Call_update_and_delete_by_id_reach_the_memory()
    {
        var cue = _rig.Seed(MemoryRig.Alpha, 20);
        _rig.Load(MemoryRig.Alpha, playheadSec: 5);

        _handlers.Handle(new CallMemoryPoint(0, cue.Id, _origin));
        Assert.Equal(20.0, _rig.Deck1.PlaybackSeconds, 3);

        _handlers.Handle(new UpdateMemoryPoint(0, cue with { Name = "Drop" }, _origin));
        Assert.Equal("Drop", Assert.Single(_rig.Stored(MemoryRig.Alpha)).Name);

        _handlers.Handle(new DeleteCalledMemory(0, _origin));
        Assert.Empty(_rig.Stored(MemoryRig.Alpha));

        var other = _rig.Seed(MemoryRig.Alpha, 30);
        _rig.Memory.ReloadAsync(0).GetAwaiter().GetResult();
        _handlers.Handle(new DeleteMemoryPoint(0, other.Id, _origin));
        Assert.Empty(_rig.Stored(MemoryRig.Alpha));
    }
}
