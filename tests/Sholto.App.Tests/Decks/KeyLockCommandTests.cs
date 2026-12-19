using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Key lock through the bus commands: each deck on its own, an event only on a real change, and a
/// track load leaves it alone. The decks start on (the deck's default) for every test.</summary>
public class KeyLockCommandTests
{
    private static readonly Origin Keyboard = new(InterfaceIds.Bench, "test", "key.k");

    private readonly DeckSessionRig _deck1 = new(new ScriptedPorts(new TestDeckFactory().Create()));
    private readonly DeckSessionRig _deck2 = new(new ScriptedPorts(new TestDeckFactory().Create()));
    private readonly KeyLockCommandHandlers _handlers;
    private readonly List<bool> _chosen1 = [];

    public KeyLockCommandTests()
    {
        // Key lock is on by default; set it here so the tests do not depend on how the test deck was built.
        _deck1.Session.RestoreKeyLock(true);
        _deck2.Session.RestoreKeyLock(true);
        _deck1.Session.KeyLockChosen += _chosen1.Add;
        _handlers = new KeyLockCommandHandlers(new DeckPair(_deck1.Session, _deck2.Session));
    }

    private RecordingHandler<DeckKeyLockChanged> Watch(DeckSessionRig rig)
    {
        var handler = new RecordingHandler<DeckKeyLockChanged>();
        rig.Bus.Subscribe(handler);
        handler.Received.Clear();   // drop the replay
        return handler;
    }

    [Fact]
    public void A_fresh_deck_starts_key_locked_and_replays_it()
    {
        var rig = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()));
        var handler = new RecordingHandler<DeckKeyLockChanged>();

        rig.Bus.Subscribe(handler);

        Assert.True(rig.Session.KeyLock);
        Assert.Equal([new DeckKeyLockChanged(0, true)], handler.Received);
    }

    [Fact]
    public void A_late_subscriber_is_replayed_the_key_lock()
    {
        var handler = new RecordingHandler<DeckKeyLockChanged>();
        _deck1.Bus.Subscribe(handler);

        Assert.Equal(new DeckKeyLockChanged(0, true), handler.Received[^1]);
    }

    [Fact]
    public void Toggle_flips_deck_1_only_and_publishes_it()
    {
        var events = Watch(_deck1);
        var others = Watch(_deck2);

        _handlers.Handle(new ToggleKeyLock(0, Keyboard));

        Assert.False(_deck1.Session.KeyLock);
        Assert.False(_deck1.Ports.Tempo.KeyLock);
        Assert.True(_deck2.Session.KeyLock);
        Assert.Equal([new DeckKeyLockChanged(0, false)], events.Received);
        Assert.Empty(others.Received);
        Assert.Equal([false], _chosen1);
    }

    [Fact]
    public void Toggling_twice_turns_it_back_on()
    {
        var events = Watch(_deck1);

        _handlers.Handle(new ToggleKeyLock(0, Keyboard));
        _handlers.Handle(new ToggleKeyLock(0, Keyboard));

        Assert.True(_deck1.Session.KeyLock);
        Assert.Equal([new DeckKeyLockChanged(0, false), new DeckKeyLockChanged(0, true)], events.Received);
        Assert.Equal([false, true], _chosen1);
    }

    [Fact]
    public void Setting_it_on_when_already_on_publishes_nothing()
    {
        var events = Watch(_deck1);

        _handlers.Handle(new SetKeyLock(0, true, Keyboard));

        Assert.True(_deck1.Session.KeyLock);
        Assert.Empty(events.Received);
        Assert.Empty(_chosen1);
    }

    [Fact]
    public void Setting_it_off_turns_it_off()
    {
        var events = Watch(_deck1);

        _handlers.Handle(new SetKeyLock(0, false, Keyboard));

        Assert.False(_deck1.Session.KeyLock);
        Assert.Equal([new DeckKeyLockChanged(0, false)], events.Received);
        Assert.Equal([false], _chosen1);
    }

    [Fact]
    public void Deck_2_is_addressed_by_index_1()
    {
        var events = Watch(_deck2);

        _handlers.Handle(new SetKeyLock(1, false, Keyboard));

        Assert.True(_deck1.Session.KeyLock);
        Assert.False(_deck2.Session.KeyLock);
        // The test rig builds every session as index 0, so only the value is checked here.
        Assert.False(Assert.Single(events.Received).On);
    }

    [Fact]
    public void Loading_a_track_does_not_change_it()
    {
        _handlers.Handle(new SetKeyLock(0, false, Keyboard));
        var events = Watch(_deck1);
        var track = new Track("/music/a.mp3", "A", "Artist", TimeSpan.FromMinutes(3));

        _deck1.Session.BeginLoad(track);
        _deck1.Session.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);

        Assert.False(_deck1.Session.KeyLock);
        Assert.Empty(events.Received);
    }

    [Fact]
    public void Restoring_it_changes_the_deck_but_is_not_a_choice()
    {
        var events = Watch(_deck1);

        _deck1.Session.RestoreKeyLock(false);

        Assert.False(_deck1.Session.KeyLock);
        Assert.Equal([new DeckKeyLockChanged(0, false)], events.Received);
        Assert.Empty(_chosen1);
    }

    [Fact]
    public void Key_lock_does_not_change_the_playback_speed()
    {
        _deck1.Session.SetTempoPosition(0.75);
        double speed = _deck1.Session.Tempo.PlaybackSpeed;

        _handlers.Handle(new ToggleKeyLock(0, Keyboard));

        Assert.Equal(speed, _deck1.Session.Tempo.PlaybackSpeed);
    }
}
