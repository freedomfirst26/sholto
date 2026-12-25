using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Mappings.MixtrackProFx;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.Gestures;

/// <summary>Everything that does something for as long as it is held is let go when the cable comes out and when the guide opens, once,
/// and its own late release does nothing more.</summary>
public class HeldControlsTests
{
    private const int Deck = 1;

    private static readonly Dictionary<string, (ControllerEvent Press, ControllerEvent Release)> Controls = new()
    {
        ["platter"] = (new ControllerEvent.JogTouch(Deck, true), new ControllerEvent.JogTouch(Deck, false)),
        ["CUE"] = (new ControllerEvent.TransportCuePressed(Deck, false), new ControllerEvent.TransportCuePressed(Deck, false, false)),
        ["hot cue"] = (new ControllerEvent.HotCuePad(Deck, 3, false, true), new ControllerEvent.HotCuePad(Deck, 3, false, false)),
        ["echo"] = (new ControllerEvent.EchoHold(Deck, true), new ControllerEvent.EchoHold(Deck, false)),
        ["roll"] = (new ControllerEvent.RollHold(Deck, true), new ControllerEvent.RollHold(Deck, false)),
        ["crush"] = (new ControllerEvent.CrushHold(Deck, true), new ControllerEvent.CrushHold(Deck, false)),
        ["trans"] = (new ControllerEvent.TransHold(Deck, true), new ControllerEvent.TransHold(Deck, false)),
        ["reverb"] = (new ControllerEvent.ReverbHold(Deck, true), new ControllerEvent.ReverbHold(Deck, false)),
        ["flanger"] = (new ControllerEvent.FlangerHold(Deck, true), new ControllerEvent.FlangerHold(Deck, false)),
        ["filter"] = (new ControllerEvent.FilterHold(Deck, true), new ControllerEvent.FilterHold(Deck, false)),
    };

    private readonly EmittingControlSurface _surface = new();
    private readonly RecordingCommandSender _sender = new();
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private readonly IControllerInput _input;

    public HeldControlsTests()
    {
        _input = new ControllerInputFactory(new RecordingLogFactory(), phraseTransitions: true).Create(_surface, _sender, new ImmediateAppThread(), _clock);
        _input.Start();
    }

    public static TheoryData<string, bool> EveryControlBothWays()
    {
        var cases = new TheoryData<string, bool>();
        foreach (var control in Controls.Keys)
        {
            cases.Add(control, true);
            cases.Add(control, false);
        }
        return cases;
    }

    private void TakeAway(bool cable)
    {
        if (cable) _surface.EmitConnection(false);
        else _input.Handle(new InspectModeChanged(true));
    }

    [Theory]
    [MemberData(nameof(EveryControlBothWays))]
    public void A_held_control_is_let_go_once_when_the_cable_comes_out_or_the_guide_opens(string control, bool cable)
    {
        var (press, release) = Controls[control];
        _surface.Emit(press);
        _surface.Emit(release);
        var expected = _sender.Sent[^1];   // what its own release sends
        Assert.True(Assert.IsAssignableFrom<IHoldCommand>(expected).IsRelease);
        _sender.Sent.Clear();

        _surface.Emit(press);
        TakeAway(cable);
        Assert.Equal(2, _sender.Sent.Count);
        Assert.Equal(expected, _sender.Sent[^1]);

        _surface.Emit(release);
        TakeAway(cable);
        Assert.Equal(2, _sender.Sent.Count);
    }

    [Theory]
    [MemberData(nameof(EveryControlBothWays))]
    public void A_control_that_was_let_go_leaves_nothing_to_let_go(string control, bool cable)
    {
        _surface.Emit(Controls[control].Press);
        _surface.Emit(Controls[control].Release);
        _sender.Sent.Clear();

        TakeAway(cable);

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Several_controls_are_all_let_go_and_can_be_pressed_again()
    {
        foreach (var (press, _) in Controls.Values) _surface.Emit(press);
        _sender.Sent.Clear();

        TakeAway(cable: true);

        Assert.Equal(Controls.Count, _sender.Sent.Count);
        Assert.All(_sender.Sent, sent => Assert.True(((IHoldCommand)sent).IsRelease));

        _surface.EmitConnection(true);
        _surface.Emit(Controls["echo"].Press);
        Assert.False(((IHoldCommand)_sender.Sent[^1]).IsRelease);
    }

    [Fact]
    public void Closing_the_guide_lets_nothing_go()
    {
        _surface.Emit(Controls["echo"].Press);
        _sender.Sent.Clear();

        _input.Handle(new InspectModeChanged(false));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void A_browse_press_that_is_taken_away_is_neither_a_short_press_nor_a_hold()
    {
        _surface.Emit(new ControllerEvent.BrowsePressed());

        TakeAway(cable: true);
        _clock.Advance(TimeSpan.FromSeconds(5));
        _clock.Tick();
        _surface.Emit(new ControllerEvent.BrowseReleased());

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Shift_with_a_hot_cue_pad_deletes_and_letting_the_pad_go_does_nothing()
    {
        _surface.Emit(new ControllerEvent.HotCuePad(Deck, 3, true, true));
        Assert.IsType<Sholto.Data.Cues.DeleteHotCue>(Assert.Single(_sender.Sent));

        _surface.Emit(new ControllerEvent.HotCuePad(Deck, 3, true, false));
        TakeAway(cable: true);

        Assert.Single(_sender.Sent);
    }

    // The FLX4 sends a pad on another channel, and CUE as another note, while SHIFT is down.
    [Theory]
    [InlineData(8, 0x03, 9, 0x03)]
    [InlineData(1, 0x0C, 1, 0x48)]
    public void SHIFT_pressed_while_a_pad_or_CUE_is_held_does_not_lose_its_release(int channel, int key, int shiftedChannel, int shiftedKey)
    {
        var mapping = new DdjFlx4Mapping();
        _surface.Emit(mapping.Translate(new NoteEvent(channel, key, 127, IsDown: true))!);
        _surface.Emit(new ControllerEvent.DeckShift(0, true));

        _surface.Emit(mapping.Translate(new NoteEvent(shiftedChannel, shiftedKey, 0, IsDown: false))!);

        var release = Assert.IsAssignableFrom<IHoldCommand>(_sender.Sent[^1]);
        Assert.True(release.IsRelease);
        Assert.Equal(0, release.Deck);
        TakeAway(cable: true);
        Assert.False(_sender.Sent[^1] is IHoldCommand);   // only SHIFT was still down
    }

    [Fact]
    public void A_Mixtrack_wheel_turned_after_the_cable_came_back_is_the_edge_not_the_platter()
    {
        var mapping = new NumarkDjMapping(new MixtrackProFxOptions());
        _surface.Emit(mapping.Translate(new NoteEvent(1, 0x06, 127, IsDown: true))!);
        TakeAway(cable: true);
        Assert.False(Assert.IsType<TouchPlatter>(_sender.Sent[^1]).Touching);
        _surface.EmitConnection(true);

        _surface.Emit(mapping.Translate(new CcEvent(1, 0x06, 1))!);

        Assert.Equal(PlatterSurface.SideRing, Assert.IsType<TurnPlatter>(_sender.Sent[^1]).Surface);
    }
}
