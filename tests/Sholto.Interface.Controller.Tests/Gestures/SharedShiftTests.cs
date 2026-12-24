using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.Gestures;

/// <summary>A controller with one SHIFT button for both decks: held, it is held on each.</summary>
public class SharedShiftTests
{
    private readonly GestureRecognizer _recognizer = new(phraseTransitions: false);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void It_counts_for_both_decks(int deck)
    {
        Assert.Equal(GestureIds.ShiftHold, _recognizer.Recognize(new ControllerEvent.DeckShift(-1, true), DateTime.UnixEpoch)?.Id);
        Assert.True(_recognizer.IsShiftHeld(deck));
        var turn = new ControllerEvent.JogRotated(deck, 1, JogSource.TopPlatter);
        Assert.Equal(GestureIds.JogTopShiftTurn, _recognizer.Recognize(turn, DateTime.UnixEpoch)?.Id);

        _recognizer.Recognize(new ControllerEvent.DeckShift(-1, false), DateTime.UnixEpoch);
        Assert.False(_recognizer.IsShiftHeld(deck));
    }
}
