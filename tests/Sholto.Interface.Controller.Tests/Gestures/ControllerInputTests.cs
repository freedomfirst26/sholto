using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.Gestures;

public class ControllerInputTests
{
    private readonly EmittingControlSurface _surface = new();
    private readonly RecordingCommandSender _sender = new();
    private readonly QueuedAppThread _thread = new();
    private readonly ManualFrameClock _clock = new();

    public ControllerInputTests() =>
        new ControllerInputFactory(new RecordingLogFactory(), phraseTransitions: true).Create(_surface, _sender, _thread, _clock).Start();

    [Fact]
    public void An_event_is_posted_to_the_app_thread_and_sends_nothing_until_it_runs()
    {
        _surface.Emit(new ControllerEvent.PlayPressed(1));

        Assert.Equal(1, _thread.PostedCount);
        Assert.Empty(_sender.Sent);

        _thread.RunPosted();

        var play = Assert.IsType<TogglePlay>(Assert.Single(_sender.Sent));
        Assert.Equal(1, play.Deck);
        Assert.Equal(new Origin(InterfaceIds.Controller, "deck.play", "play.press", 1), play.Origin);
    }

    [Fact]
    public void Events_arrive_in_the_order_they_were_emitted()
    {
        _surface.Emit(new ControllerEvent.PlayPressed(0));
        _surface.Emit(new ControllerEvent.CueToggle(1));
        _surface.Emit(new ControllerEvent.MasterCuePressed());
        _thread.RunPosted();

        Assert.IsType<TogglePlay>(_sender.Sent[0]);
        Assert.IsType<ToggleHeadphoneCue>(_sender.Sent[1]);
        Assert.IsType<ToggleMasterCue>(_sender.Sent[2]);
    }

    [Fact]
    public void A_modifier_hold_is_sent_as_a_report_with_its_deck_and_edge()
    {
        _surface.Emit(new ControllerEvent.DeckShift(1, Pressed: true));
        _surface.Emit(new ControllerEvent.DeckShift(1, Pressed: false));
        _thread.RunPosted();

        var held = Assert.IsType<ReportControl>(_sender.Sent[0]);
        Assert.Equal((true, new Origin(InterfaceIds.Controller, "deck.shift", "shift.hold", 1)),
            (held.Pressed, held.Origin));
        var released = Assert.IsType<ReportControl>(_sender.Sent[1]);
        Assert.Equal((false, new Origin(InterfaceIds.Controller, "deck.shift", "shift.release", 1)),
            (released.Pressed, released.Origin));
    }

    [Fact]
    public void The_controller_always_sends_whatever_the_apps_mode_so_shift_tracking_never_lapses()
    {
        _surface.Emit(new ControllerEvent.DeckShift(0, Pressed: true));
        _thread.RunPosted();

        _surface.Emit(new ControllerEvent.JogTouch(0, Touching: true));
        _thread.RunPosted();

        Assert.True(Assert.IsType<TouchPlatter>(_sender.Sent[^1]).Shifted);
    }

    [Fact]
    public void The_browse_hold_is_ticked_on_the_frame_clock_and_sends_reanalyse_after_a_second()
    {
        _surface.Emit(new ControllerEvent.BrowsePressed());
        _thread.RunPosted();
        _clock.Tick();
        Assert.Empty(_sender.Sent);

        // The hold is wall-clock timed from the press; a frame a second later makes it due.
        Thread.Sleep(1050);
        _clock.Tick();

        var hold = Assert.IsType<ReanalyzeSelected>(Assert.Single(_sender.Sent));
        Assert.Equal("browse.press.hold", hold.Origin.GestureName);
    }

    [Fact]
    public void A_short_browse_press_reports_the_control_once_on_release()
    {
        _surface.Emit(new ControllerEvent.BrowsePressed());
        _thread.RunPosted();
        _clock.Tick();
        _surface.Emit(new ControllerEvent.BrowseReleased());
        _thread.RunPosted();

        var report = Assert.IsType<ReportControl>(Assert.Single(_sender.Sent));
        Assert.Equal(new Origin(InterfaceIds.Controller, "browse.knob", "browse.press.short"), report.Origin);
    }

    [Fact]
    public void The_hold_sends_once_and_releasing_it_sends_nothing_more()
    {
        _surface.Emit(new ControllerEvent.BrowsePressed());
        _thread.RunPosted();
        Thread.Sleep(1050);
        _clock.Tick();
        _clock.Tick();
        _surface.Emit(new ControllerEvent.BrowseReleased());
        _thread.RunPosted();

        Assert.Single(_sender.Sent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Shift_held_when_the_usb_drops_is_let_go_so_a_pad_does_not_delete_its_cue(int shiftDeck)
    {
        _surface.Emit(new ControllerEvent.DeckShift(shiftDeck, Pressed: true));
        _surface.EmitConnection(false);   // the release never arrives
        _surface.EmitConnection(true);
        _surface.Emit(new ControllerEvent.HotCuePad(0, 2, false, true));
        _thread.RunPosted();

        Assert.IsType<PressHotCue>(_sender.Sent[^1]);
    }

    [Fact]
    public void A_usb_drop_reports_the_held_shift_as_released_once_and_nothing_when_none_is_held()
    {
        _surface.EmitConnection(false);
        _thread.RunPosted();
        Assert.Empty(_sender.Sent);

        _surface.Emit(new ControllerEvent.DeckShift(1, Pressed: true));
        _surface.EmitConnection(false);
        _surface.EmitConnection(true);
        _thread.RunPosted();

        Assert.Equal(2, _sender.Sent.Count);
        var released = Assert.IsType<ReportControl>(_sender.Sent[1]);
        Assert.Equal((false, new Origin(InterfaceIds.Controller, "deck.shift", "shift.release", 1)), (released.Pressed, released.Origin));
    }
}
