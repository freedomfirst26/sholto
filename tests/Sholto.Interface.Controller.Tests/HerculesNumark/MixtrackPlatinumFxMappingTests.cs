using Sholto.Data.Cues;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.MixtrackPlatinumFx;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

public sealed class MixtrackPlatinumFxMappingTests() : HerculesNumarkDeviceTests(new NumarkDjMapping(new MixtrackPlatinumFxOptions()),
    new ExpectedMessages
    {
        Name = "Mixtrack Platinum FX",
        SoundCard = ["Mixtrack Platinum FX Analog", "Mixtrack Platinum FX Multichannel", "Mixtrack_Platinum_FX-"],
        StartUp = [0xF0, 0x7E, 0x00, 0x06, 0x01, 0xF7],
        LightOff = 0x01,
    }
    .OnBothDecks((e, deck) => e
        .Press(0x90 + deck, 0x00, new ControllerEvent.PlayPressed(deck))
        .Press(0x90 + deck, 0x04, new ControllerEvent.ShiftPlayPressed(deck))
        .Hold(0x90 + deck, 0x01, down => new ControllerEvent.TransportCuePressed(deck, Shifted: false, down))
        .Hold(0x90 + deck, 0x05, down => new ControllerEvent.TransportCuePressed(deck, Shifted: true, down))
        .Press(0x90 + deck, 0x02, new ControllerEvent.BeatSyncPressed(deck))
        .Press(0x90 + deck, 0x1B, new ControllerEvent.CueToggle(deck))
        .Hold(0x90 + deck, 0x20, down => new ControllerEvent.DeckShift(deck, down))
        .Hold(0x90 + deck, 0x06, down => new ControllerEvent.JogTouch(deck, down))
        .Press(0x90 + deck, 0x2B, new ControllerEvent.KeyShiftPad(deck, 0, Pressed: true))
        .Press(0x90 + deck, 0x2C, new ControllerEvent.CycleTempoRange(deck))
        .Press(0x94 + deck, 0x40, new ControllerEvent.BeatLoopToggle(deck, Bars: 4))
        .Press(0x94 + deck, 0x41, new ControllerEvent.Reloop(deck))
        .Press(0x94 + deck, 0x34, new ControllerEvent.CueLoopCall(deck, CallDirection.Previous))
        .Press(0x94 + deck, 0x35, new ControllerEvent.CueLoopCall(deck, CallDirection.Next))
        .Press(0x94 + deck, 0x36, new ControllerEvent.LoopIn(deck))
        .Press(0x94 + deck, 0x37, new ControllerEvent.LoopOut(deck))
        .Pads(0x94 + deck, 0x14, 8, deck, PadPage.HotCue)
        .Pads(0x94 + deck, 0x1C, 8, deck, PadPage.HotCue, shifted: true)
        .Press(0x9F, 0x02 + deck, new ControllerEvent.LoadToDeck(deck))
        .Control(0xB0 + deck, 0x06, v => e.Wheel(deck, v, 2, JogSource.ByTouch))
        .Control(0xB0 + deck, 0x09, v => new ControllerEvent.TempoMoved(deck, e.Centred(v)))
        .Control(0xB0 + deck, 0x16, v => new ControllerEvent.TrimMoved(deck, e.Centred(v)))
        .Control(0xB0 + deck, 0x17, v => new ControllerEvent.EqMoved(deck, EqBand.High, e.Centred(v)))
        .Control(0xB0 + deck, 0x18, v => new ControllerEvent.EqMoved(deck, EqBand.Mid, e.Centred(v)))
        .Control(0xB0 + deck, 0x19, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB0 + deck, 0x1A, v => new ControllerEvent.FilterMoved(deck, e.Plain(v)))
        .Control(0xB0 + deck, 0x1C, v => new ControllerEvent.ChannelVolumeMoved(deck, e.Plain(v)))
        .Light(deck, LightFunction.Play, 0x90 + deck, 0x00)
        .Light(deck, LightFunction.TransportCue, 0x90 + deck, 0x01)
        .Light(deck, LightFunction.BeatSync, 0x90 + deck, 0x02)
        .Light(deck, LightFunction.Cue, 0x90 + deck, 0x1B)
        .Light(deck, LightFunction.LoopIn, 0x94 + deck, 0x40))
    .Hold(0x9F, 0x06, down => down ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased())
    .Control(0xBF, 0x00, v => v == 0 ? null : new ControllerEvent.BrowseRotated(v < 64 ? v : v - 128))
    .Control(0xBF, 0x08, v => new ControllerEvent.CrossfaderMoved(v / 127.0))
    .Control(0xBF, 0x0D, v => new ControllerEvent.HeadphoneMixMoved(v / 127.0)));
