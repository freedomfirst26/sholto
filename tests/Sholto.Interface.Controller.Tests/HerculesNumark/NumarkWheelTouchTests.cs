using Sholto.Interface.Controller.Mappings.MixtrackProFx;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>A Mixtrack's wheel sends one message for its top and its edge: a hand on the top tells them apart.</summary>
public class NumarkWheelTouchTests
{
    private readonly NumarkDjMapping _mapping = new(new MixtrackProFxOptions());

    [Fact]
    public void A_turn_is_the_platters_while_a_hand_is_on_that_deck_and_the_edges_otherwise()
    {
        Assert.Equal(new ControllerEvent.JogRotated(0, 2, JogSource.SideRing), Turn(channel: 1, value: 1));

        _mapping.Translate(new NoteEvent(1, 0x06, 127, IsDown: true));
        Assert.Equal(new ControllerEvent.JogRotated(0, -2, JogSource.TopPlatter), Turn(channel: 1, value: 127));
        Assert.Equal(new ControllerEvent.JogRotated(1, 2, JogSource.SideRing), Turn(channel: 2, value: 1));

        _mapping.Translate(new NoteEvent(1, 0x06, 0, IsDown: false));
        Assert.Equal(new ControllerEvent.JogRotated(0, 2, JogSource.SideRing), Turn(channel: 1, value: 1));
    }

    private ControllerEvent? Turn(int channel, int value) => _mapping.Translate(new CcEvent(channel, 0x06, value));
}
