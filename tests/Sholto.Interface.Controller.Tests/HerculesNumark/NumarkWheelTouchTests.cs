using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.MixtrackProFx;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>A Mixtrack's wheel sends one message for its top and its edge: a hand on the top tells them apart.</summary>
public class NumarkWheelTouchTests
{
    private readonly NumarkDjMapping _mapping = new(new MixtrackProFxOptions());
    private readonly GestureRecognizer _recognizer = new(phraseTransitions: true);

    [Fact]
    public void A_turn_is_the_platters_while_a_hand_is_on_that_deck_and_the_edges_otherwise()
    {
        Assert.Equal((GestureIds.JogRingTurn, 0), Turn(channel: 1));

        Touch(isDown: true);
        Assert.Equal((GestureIds.JogTopTurn, 0), Turn(channel: 1));
        Assert.Equal((GestureIds.JogRingTurn, 1), Turn(channel: 2));

        Touch(isDown: false);
        Assert.Equal((GestureIds.JogRingTurn, 0), Turn(channel: 1));
    }

    private (string, int) Turn(int channel) => Recognize(_mapping.Translate(new CcEvent(channel, 0x06, 1)));

    private void Touch(bool isDown) => Recognize(_mapping.Translate(new NoteEvent(1, 0x06, isDown ? 127 : 0, isDown)));

    private (string, int) Recognize(ControllerEvent? evt)
    {
        var gesture = _recognizer.Recognize(evt!, DateTime.UnixEpoch)!.Value;
        return (gesture.Id, gesture.Deck);
    }
}
