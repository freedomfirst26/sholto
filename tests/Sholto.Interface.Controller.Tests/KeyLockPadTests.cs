using Sholto.Data;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>KEY SHIFT page (Shift + SAMPLER): pad 1 (note 0x70 on the deck's pad channel) toggles that deck's
/// Key lock and is lit while it is on; pads 2-8 do nothing and stay dark.</summary>
public class KeyLockPadTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly DdjFlx4Options _o = new();
    private readonly DdjFlx4Mapping _mapping = new();
    private readonly GestureRecognizer _recognizer = new(phraseTransitions: true);
    private readonly RecordingCommandSender _sender = new();

    private ControllerEvent? Down(int channel, int key) => _mapping.Translate(new NoteEvent(channel, key, 127, IsDown: true));
    private ControllerEvent? Up(int channel, int key) => _mapping.Translate(new NoteEvent(channel, key, 0, IsDown: false));

    private IReadOnlyList<object> Send(int channel, int key, bool down = true)
    {
        _sender.Sent.Clear();
        var evt = down ? Down(channel, key) : Up(channel, key);
        if (evt is not null && _recognizer.Recognize(evt, T0) is { } gesture)
            new GestureCommandTranslator(_sender, _recognizer, new RecordingLogFactory().Create("Controller")).Translate(gesture);
        return [.. _sender.Sent];
    }

    [Fact]
    public void Pad_one_on_deck_one_is_a_key_shift_pad_press()
    {
        Assert.Equal(new ControllerEvent.KeyShiftPad(0, 0, true), Down(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase));
    }

    [Fact]
    public void Pad_one_on_deck_two_is_a_key_shift_pad_press()
    {
        Assert.Equal(new ControllerEvent.KeyShiftPad(1, 0, true), Down(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase));
    }

    [Fact]
    public void Releasing_pad_one_sends_nothing()
    {
        Assert.Empty(Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase, down: false));
    }

    [Fact]
    public void Pad_one_toggles_key_lock_from_pad_one()
    {
        var toggle = Assert.IsType<ToggleKeyLock>(Assert.Single(Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase)));

        Assert.Equal(0, toggle.Deck);
        Assert.Equal("deck.pad.1", toggle.Origin.ControlId);
        Assert.Equal(GestureIds.PadKeyLockToggle, toggle.Origin.GestureName);
        Assert.Equal(InterfaceIds.Controller, toggle.Origin.InterfaceId);
    }

    [Fact]
    public void Pad_one_on_deck_two_toggles_deck_twos_key_lock()
    {
        Assert.Equal(1, Assert.IsType<ToggleKeyLock>(Assert.Single(Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase))).Deck);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Pads_two_to_eight_send_no_command(int pad)
    {
        Assert.Empty(Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase + pad));
        Assert.Empty(Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase + pad));
    }

    [Fact]
    public void Key_lock_on_lights_key_shift_pad_one_and_off_darkens_it()
    {
        var surface = new RecordingControlSurface();
        var bus = new DataBus(new ThrowingFailureSink());
        using var feedback = new ControllerFeedback(surface, bus, new ManualFrameClock(T0));
        feedback.Subscribe();

        bus.Publish(new DeckKeyLockChanged(0, true));
        Assert.Equal(PadLight.On, surface.Pads[0, (int)PadPage.KeyShift, 0]);
        Assert.Equal(PadLight.Off, surface.Pads[1, (int)PadPage.KeyShift, 0]);

        bus.Publish(new DeckKeyLockChanged(0, false));
        Assert.Equal(PadLight.Off, surface.Pads[0, (int)PadPage.KeyShift, 0]);
    }

    [Fact]
    public void Key_shift_pads_two_to_eight_stay_dark_with_key_lock_on()
    {
        var surface = new RecordingControlSurface();
        var bus = new DataBus(new ThrowingFailureSink());
        using var feedback = new ControllerFeedback(surface, bus, new ManualFrameClock(T0));
        feedback.Subscribe();

        bus.Publish(new DeckKeyLockChanged(0, true));
        bus.Publish(new DeckKeyLockChanged(1, true));
        feedback.Reapply();

        for (var deck = 0; deck < 2; deck++)
            for (var pad = 1; pad < 8; pad++)
                Assert.Equal(PadLight.Off, surface.Pads[deck, (int)PadPage.KeyShift, pad]);
    }

    [Fact]
    public void A_key_lock_state_published_before_subscribe_lights_pad_one_and_survives_a_reapply()
    {
        var surface = new RecordingControlSurface();
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Publish(new DeckKeyLockChanged(1, true));
        using var feedback = new ControllerFeedback(surface, bus, new ManualFrameClock(T0));

        feedback.Subscribe();
        Assert.Equal(PadLight.On, surface.Pads[1, (int)PadPage.KeyShift, 0]);

        surface.SetPadLight(1, PadPage.KeyShift, 0, PadLight.Off);
        feedback.Reapply();
        Assert.Equal(PadLight.On, surface.Pads[1, (int)PadPage.KeyShift, 0]);
    }

    [Fact]
    public void Key_lock_lights_pad_one_on_the_key_shift_note()
    {
        var midi = new FakeMidiConnection();
        var controller = new ControllerSurface(midi);
        controller.Connect();
        var bus = new DataBus(new ThrowingFailureSink());
        using var feedback = new ControllerFeedback(controller, bus, new ManualFrameClock(T0));
        feedback.Subscribe();
        midi.Sent.Clear();

        bus.Publish(new DeckKeyLockChanged(0, true));

        Assert.Contains(new byte[] { 0x97, 0x70, 0x7F }, midi.Sent, new BytesComparer());
    }

    private sealed class ThrowingFailureSink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw failure.Exception;
    }
}
