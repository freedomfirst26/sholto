using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Tests.Pipeline;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The BEAT FX section: event → gesture (deckless) → Beat FX command, stamped with the guide's control id.</summary>
public class BeatFxGestureTests
{
    private readonly Flx4PipelineRig _flx4 = new();

    private (Gesture Gesture, object Command) Run(ControllerEvent evt)
    {
        var (gesture, commands) = _flx4.Run(evt);
        Assert.NotNull(gesture);
        return (gesture.Value, Assert.Single(commands));
    }

    private static Origin Expected(string control, string gesture) =>
        new(InterfaceIds.Controller, control, gesture, Origin.NoDeck);

    [Fact]
    public void Fx_select_up_steps_to_the_next_effect()
    {
        var (g, cmd) = Run(new ControllerEvent.BeatFxSelect(+1));
        Assert.Equal("beatfx.select.next", g.Id);
        Assert.Equal(-1, g.Deck);
        Assert.Equal(new StepBeatFxSelect(+1, Expected("fx.select.up", "beatfx.select.next")), cmd);
    }

    [Fact]
    public void Fx_select_down_steps_to_the_previous_effect()
    {
        var (g, cmd) = Run(new ControllerEvent.BeatFxSelect(-1));
        Assert.Equal("beatfx.select.prev", g.Id);
        Assert.Equal(new StepBeatFxSelect(-1, Expected("fx.select.down", "beatfx.select.prev")), cmd);
    }

    [Fact]
    public void Fx_on_off_toggles()
    {
        var (g, cmd) = Run(new ControllerEvent.BeatFxOnOffPressed());
        Assert.Equal("beatfx.toggle", g.Id);
        Assert.Equal(new ToggleBeatFx(Expected("fx.onoff", "beatfx.toggle")), cmd);
    }

    [Fact]
    public void Level_depth_sets_the_level()
    {
        var (g, cmd) = Run(new ControllerEvent.BeatFxLevelMoved(0.25));
        Assert.Equal("beatfx.level", g.Id);
        Assert.Equal(new SetBeatFxLevel(0.25, Expected("fx.leveldepth", "beatfx.level")), cmd);
    }

    [Theory]
    [InlineData(BeatFxChannel.Deck1)]
    [InlineData(BeatFxChannel.Deck2)]
    [InlineData(BeatFxChannel.Both)]
    public void Ch_select_sets_the_channel(BeatFxChannel channel)
    {
        var (g, cmd) = Run(new ControllerEvent.BeatFxChannelSelected(channel));
        Assert.Equal("beatfx.channel", g.Id);
        Assert.Equal(new SetBeatFxChannel(channel, Expected("fx.channelselect", "beatfx.channel")), cmd);
    }

    [Fact]
    public void Shift_held_does_not_change_the_beat_fx_gestures()
    {
        _flx4.Run(new ControllerEvent.DeckShift(0, true));
        var (g, _) = Run(new ControllerEvent.BeatFxOnOffPressed());
        Assert.Equal("beatfx.toggle", g.Id);
    }

    [Fact]
    public void The_beat_arrows_still_send_the_shared_length_change()
    {
        var (g, cmd) = Run(new ControllerEvent.NudgeGrid(-1, +1));
        Assert.Equal("beatfx.longer", g.Id);
        Assert.IsType<ChangeBeatFxLength>(cmd);
    }
}
