using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Controller.PlayLights;
using Sholto.Interface.Controller.Tests.Pipeline;

namespace Sholto.Interface.Controller.Tests;

/// <summary>KEY SHIFT page (Shift + SAMPLER): pad 1 (note 0x70 on the deck's pad channel) toggles that deck's
/// Key lock and is lit while it is on; pads 2-8 do nothing and stay dark.</summary>
public class KeyLockPadTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly DdjFlx4Options _o = new();
    private readonly Flx4PipelineRig _flx4 = new();

    [Fact]
    public void Pad_one_on_deck_one_is_a_key_shift_pad_press()
    {
        Assert.Equal(new ControllerEvent.KeyShiftPad(0, 0, true), _flx4.Down(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase));
    }

    [Fact]
    public void Pad_one_on_deck_two_is_a_key_shift_pad_press()
    {
        Assert.Equal(new ControllerEvent.KeyShiftPad(1, 0, true), _flx4.Down(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase));
    }

    [Fact]
    public void Releasing_pad_one_sends_nothing()
    {
        Assert.Empty(_flx4.Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase, down: false));
    }

    [Fact]
    public void Pad_one_toggles_key_lock_from_pad_one()
    {
        var toggle = Assert.IsType<ToggleKeyLock>(Assert.Single(_flx4.Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase)));

        Assert.Equal(0, toggle.Deck);
        Assert.Equal("deck.pad.1", toggle.Origin.ControlId);
        Assert.Equal(GestureIds.PadKeyLockToggle, toggle.Origin.GestureName);
        Assert.Equal(InterfaceIds.Controller, toggle.Origin.InterfaceId);
    }

    [Fact]
    public void Pad_one_on_deck_two_toggles_deck_twos_key_lock()
    {
        Assert.Equal(1, Assert.IsType<ToggleKeyLock>(Assert.Single(_flx4.Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase))).Deck);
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
        Assert.Empty(_flx4.Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase + pad));
        Assert.Empty(_flx4.Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase + pad));
    }

    [Fact]
    public void Key_lock_on_lights_key_shift_pad_one_and_off_darkens_it()
    {
        var surface = new RecordingControlSurface();
        var bus = new DataBus(new ThrowingFailureSink());
        using var feedback = new ControllerFeedback(surface, bus, new LoopLightBlinker(surface, new ManualFrameClock(T0)), new NullPlayLightChase(surface));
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
        using var feedback = new ControllerFeedback(surface, bus, new LoopLightBlinker(surface, new ManualFrameClock(T0)), new NullPlayLightChase(surface));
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
        using var feedback = new ControllerFeedback(surface, bus, new LoopLightBlinker(surface, new ManualFrameClock(T0)), new NullPlayLightChase(surface));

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
        using var feedback = new ControllerFeedback(controller, bus, new LoopLightBlinker(controller, new ManualFrameClock(T0)), new NullPlayLightChase(controller));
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
