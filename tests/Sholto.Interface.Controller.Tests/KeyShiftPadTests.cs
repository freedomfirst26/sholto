using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Controller.Tests.Pipeline;

namespace Sholto.Interface.Controller.Tests;

/// <summary>KEY SHIFT page (Shift + SAMPLER): pad 2 takes the deck's key down a semitone, pad 3 up and pad 4 back;
/// pad 4 is lit while the key is shifted.</summary>
public class KeyShiftPadTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly DdjFlx4Options _o = new();
    private readonly Flx4PipelineRig _flx4 = new();

    [Theory]
    [InlineData(1, -1, "deck.pad.2")]
    [InlineData(2, 1, "deck.pad.3")]
    public void Pads_two_and_three_shift_the_key_by_a_semitone(int pad, int semitones, string control)
    {
        var shift = Assert.IsType<ShiftKey>(Assert.Single(_flx4.Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase + pad)));

        Assert.Equal((1, semitones, control), (shift.Deck, shift.Semitones, shift.Origin.ControlId));
        Assert.Empty(_flx4.Send(_o.PadDeck1Channel, _o.PadKeyShiftNoteBase + pad, down: false));
    }

    [Fact]
    public void Pad_four_puts_the_key_back()
    {
        var reset = Assert.IsType<ResetKeyShift>(Assert.Single(_flx4.Send(_o.PadDeck0Channel, _o.PadKeyShiftNoteBase + 3)));

        Assert.Equal((0, "deck.pad.4"), (reset.Deck, reset.Origin.ControlId));
    }

    [Fact]
    public void Pad_four_is_lit_while_that_decks_key_is_shifted()
    {
        var surface = new RecordingControlSurface();
        var bus = new DataBus(new ThrowingFailureSink());
        using var feedback = new ControllerFeedback(surface, bus, new LoopLightBlinker(surface, new ManualFrameClock(T0)));
        feedback.Subscribe();

        bus.Publish(new DeckKeyShiftChanged(0, -2));
        Assert.Equal(PadLight.On, surface.Pads[0, (int)PadPage.KeyShift, 3]);
        Assert.Equal(PadLight.Off, surface.Pads[1, (int)PadPage.KeyShift, 3]);

        bus.Publish(new DeckKeyShiftChanged(0, 0));
        Assert.Equal(PadLight.Off, surface.Pads[0, (int)PadPage.KeyShift, 3]);
    }

    private sealed class ThrowingFailureSink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw failure.Exception;
    }
}
