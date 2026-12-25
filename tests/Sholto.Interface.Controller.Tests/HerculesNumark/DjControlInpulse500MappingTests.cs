using Sholto.Data.Loops;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.HerculesDj;
using Sholto.Interface.Controller.Mappings.DjControlInpulse500;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

public sealed class DjControlInpulse500MappingTests() : HerculesNumarkDeviceTests(new HerculesDjMapping(new DjControlInpulse500Options()),
    new ExpectedMessages
    {
        Name = "DJControl Inpulse 500",
        SoundCard = ["DJControl Inpulse 500 Analog", "DJControl Inpulse 500 Multichannel", "DJControl_Inpulse_500-"],
    }
    .OnBothDecks((e, deck) => e
        .Press(0x91 + deck, 0x07, new ControllerEvent.PlayPressed(deck))
        .Hold(0x91 + deck, 0x06, down => new ControllerEvent.TransportCuePressed(deck, Shifted: false, down))
        .Press(0x91 + deck, 0x05, new ControllerEvent.BeatSyncPressed(deck))
        .Hold(0x91 + deck, 0x08, down => new ControllerEvent.JogTouch(deck, down))
        .Press(0x91 + deck, 0x0C, new ControllerEvent.CueToggle(deck))
        .Hold(0x91 + deck, 0x04, down => new ControllerEvent.DeckShift(deck, down))
        .Press(0x91 + deck, 0x0D, new ControllerEvent.LoadToDeck(deck))
        .Press(0x91 + deck, 0x09, new ControllerEvent.LoopIn(deck))
        .Press(0x91 + deck, 0x0A, new ControllerEvent.LoopOut(deck))
        .Press(0x91 + deck, 0x2C, new ControllerEvent.Reloop(deck, ExitsRunningLoop: true))
        .Press(0x94 + deck, 0x07, new ControllerEvent.ShiftPlayPressed(deck))
        .Hold(0x94 + deck, 0x06, down => new ControllerEvent.TransportCuePressed(deck, Shifted: true, down))
        .Press(0x94 + deck, 0x05, new ControllerEvent.CycleTempoRange(deck))
        .Hold(0x94 + deck, 0x08, down => new ControllerEvent.JogTouch(deck, down))
        .Press(0x94 + deck, 0x09, new ControllerEvent.LoopAdjust(deck, LoopEdge.In))
        .Press(0x94 + deck, 0x0A, new ControllerEvent.LoopAdjust(deck, LoopEdge.Out))
        .Press(0x94 + deck, 0x2C, new ControllerEvent.BeatLoopToggle(deck, Bars: 4))
        .Press(0x91 + deck, 0x0F, new ControllerEvent.PadPageSelected(deck, PadPage.HotCue))
        .Press(0x91 + deck, 0x10, new ControllerEvent.PadPageSelected(deck, PadPage.BeatLoop))
        .Press(0x91 + deck, 0x12, new ControllerEvent.PadPageSelected(deck, PadPage.Sampler))
        .Press(0x91 + deck, 0x13, new ControllerEvent.PadPageSelected(deck, PadPage.KeyShift))
        .Press(0x91 + deck, 0x15, new ControllerEvent.PadPageSelected(deck, PadPage.PadFx1))
        .Press(0x91 + deck, 0x16, new ControllerEvent.PadPageSelected(deck, PadPage.BeatJump))
        .Pads(0x96 + deck, 0x00, 8, deck, PadPage.HotCue)
        .Pads(0x96 + deck, 0x08, 8, deck, PadPage.HotCue, shifted: true)
        .Pads(0x96 + deck, 0x10, 8, deck, PadPage.BeatLoop)
        .Pads(0x96 + deck, 0x18, 8, deck, PadPage.BeatLoop, shifted: true)
        .Pads(0x96 + deck, 0x30, 8, deck, PadPage.Sampler)
        .Pads(0x96 + deck, 0x38, 8, deck, PadPage.Sampler, shifted: true)
        .Pads(0x96 + deck, 0x40, 8, deck, PadPage.KeyShift)
        .Pads(0x96 + deck, 0x48, 8, deck, PadPage.KeyShift, shifted: true)
        .Pads(0x96 + deck, 0x60, 8, deck, PadPage.PadFx1)
        .Pads(0x96 + deck, 0x68, 8, deck, PadPage.PadFx1, shifted: true)
        .Pads(0x96 + deck, 0x70, 8, deck, PadPage.BeatJump)
        .Pads(0x96 + deck, 0x78, 8, deck, PadPage.BeatJump, shifted: true)
        .Control(0xB1 + deck, 0x00, v => new ControllerEvent.ChannelVolumeMoved(deck, e.Plain(v)))
        .Control(0xB1 + deck, 0x01, v => new ControllerEvent.FilterMoved(deck, e.Plain(v)))
        .Control(0xB1 + deck, 0x02, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB1 + deck, 0x03, v => new ControllerEvent.EqMoved(deck, EqBand.Mid, e.Centred(v)))
        .Control(0xB1 + deck, 0x04, v => new ControllerEvent.EqMoved(deck, EqBand.High, e.Centred(v)))
        .Control(0xB1 + deck, 0x05, v => new ControllerEvent.TrimMoved(deck, e.Centred(v)))
        .Control(0xB1 + deck, 0x08, v => new ControllerEvent.TempoMoved(deck, 1.0 - e.Centred(v)))
        .Control(0xB1 + deck, 0x09, v => e.Wheel(deck, v, 3, JogSource.SideRing))
        .Control(0xB1 + deck, 0x0A, v => e.Wheel(deck, v, 3, JogSource.TopPlatter))
        .Control(0xB4 + deck, 0x00, v => new ControllerEvent.ChannelVolumeMoved(deck, e.Plain(v)))
        .Control(0xB4 + deck, 0x01, v => new ControllerEvent.FilterMoved(deck, e.Plain(v)))
        .Control(0xB4 + deck, 0x02, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB4 + deck, 0x03, v => new ControllerEvent.EqMoved(deck, EqBand.Mid, e.Centred(v)))
        .Control(0xB4 + deck, 0x04, v => new ControllerEvent.EqMoved(deck, EqBand.High, e.Centred(v)))
        .Control(0xB4 + deck, 0x05, v => new ControllerEvent.TrimMoved(deck, e.Centred(v)))
        .Control(0xB4 + deck, 0x08, v => new ControllerEvent.TempoMoved(deck, 1.0 - e.Centred(v)))
        .Control(0xB4 + deck, 0x09, v => e.Wheel(deck, v, 3, JogSource.SideRing))
        .Control(0xB4 + deck, 0x0A, v => e.Wheel(deck, v, 3, JogSource.TopPlatter))
        .Light(deck, LightFunction.Play, 0x91 + deck, 0x07)
        .Light(deck, LightFunction.TransportCue, 0x91 + deck, 0x06)
        .Light(deck, LightFunction.BeatSync, 0x91 + deck, 0x05)
        .Light(deck, LightFunction.Cue, 0x91 + deck, 0x0C)
        .Light(deck, LightFunction.LoopIn, 0x91 + deck, 0x09)
        .Light(deck, LightFunction.LoopOut, 0x91 + deck, 0x0A))
    .Hold(0x90, 0x00, down => down ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased())
    .Control(0xB0, 0x01, v => v == 0 ? null : new ControllerEvent.BrowseRotated(v < 64 ? v : v - 128))
    .Control(0xB0, 0x00, v => new ControllerEvent.CrossfaderMoved(v / 127.0)));
