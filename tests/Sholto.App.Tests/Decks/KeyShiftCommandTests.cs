using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Decks;

/// <summary>Key shift through the bus commands: each deck on its own, stopped at the limit, an event only on a real
/// change, and a new track starts in its own key.</summary>
public class KeyShiftCommandTests
{
    private static readonly Origin Pad = new(InterfaceIds.Bench, "test", "pad");

    private readonly DeckSessionRig _deck1 = new(new ScriptedPorts(new TestDeckFactory().Create()));
    private readonly DeckSessionRig _deck2 = new(new ScriptedPorts(new TestDeckFactory().Create()));
    private readonly DeckTuningCommandHandlers _handlers;
    private readonly RecordingHandler<DeckKeyShiftChanged> _events = new();

    public KeyShiftCommandTests()
    {
        _handlers = new DeckTuningCommandHandlers(new DeckPair(_deck1.Session, _deck2.Session));
        _deck1.Bus.Subscribe(_events);
        _events.Received.Clear();   // drop the replay
    }

    [Fact]
    public void Shifts_add_up_on_their_own_deck_and_reset_goes_back()
    {
        _handlers.Handle(new ShiftKey(0, 1, Pad));
        _handlers.Handle(new ShiftKey(0, 1, Pad));
        Assert.Equal(2, _deck1.Session.KeyShift);
        Assert.Equal(2, _deck1.Ports.Tempo.KeyShift);
        Assert.Equal(0, _deck2.Session.KeyShift);

        _handlers.Handle(new ResetKeyShift(0, Pad));
        Assert.Equal(0, _deck1.Session.KeyShift);
        Assert.Equal([new DeckKeyShiftChanged(0, 1), new DeckKeyShiftChanged(0, 2), new DeckKeyShiftChanged(0, 0)], _events.Received);
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(-1, -6)]
    public void The_shift_stops_at_six_semitones_and_says_nothing_more(int step, int limit)
    {
        for (var i = 0; i < 9; i++) _handlers.Handle(new ShiftKey(0, step, Pad));

        Assert.Equal(limit, _deck1.Session.KeyShift);
        Assert.Equal(6, _events.Received.Count);
    }

    [Fact]
    public void Resetting_an_unshifted_deck_says_nothing()
    {
        _handlers.Handle(new ResetKeyShift(0, Pad));

        Assert.Empty(_events.Received);
    }

    [Fact]
    public void The_speed_and_key_lock_are_left_alone()
    {
        _deck1.Session.RestoreKeyLock(false);
        var speed = _deck1.Ports.Tempo.PlaybackSpeed;

        _handlers.Handle(new ShiftKey(0, 3, Pad));

        Assert.Equal(speed, _deck1.Ports.Tempo.PlaybackSpeed);
        Assert.False(_deck1.Session.KeyLock);
    }

    [Theory]
    [InlineData(9, false, 2, "10A")]   // 8A up two semitones
    [InlineData(9, false, -1, "1A")]
    [InlineData(0, true, -1, "1B")]    // 8B down past C
    public void A_shifted_key_moves_on_the_wheel(int pitchClass, bool isMajor, int semitones, string camelot) =>
        Assert.Equal(camelot, new KeyRef(pitchClass, isMajor).Shifted(semitones).ToCamelot());
}
