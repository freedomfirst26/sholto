using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.HerculesDj;
using Sholto.Interface.Controller.Mappings.DjControlStarlight;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

public sealed class DjControlStarlightMappingTests() : HerculesNumarkDeviceTests(new HerculesDjMapping(new DjControlStarlightOptions()),
    new ExpectedMessages
    {
        Name = "DJControl Starlight",
        SoundCard = ["DJControl Starlight Analog", "DJControl Starlight Multichannel", "DJControl_Starlight-"],
    }
    .OnBothDecks((e, deck) => e
        .Press(0x91 + deck, 0x07, new ControllerEvent.PlayPressed(deck))
        .Hold(0x91 + deck, 0x06, down => new ControllerEvent.TransportCuePressed(deck, Shifted: false, down))
        .Press(0x91 + deck, 0x05, new ControllerEvent.BeatSyncPressed(deck))
        .Hold(0x91 + deck, 0x08, down => new ControllerEvent.JogTouch(deck, down))
        .Press(0x91 + deck, 0x0C, new ControllerEvent.CueToggle(deck))
        .Press(0x94 + deck, 0x07, new ControllerEvent.ShiftPlayPressed(deck))
        .Hold(0x94 + deck, 0x06, down => new ControllerEvent.TransportCuePressed(deck, Shifted: true, down))
        .Press(0x94 + deck, 0x05, new ControllerEvent.CycleTempoRange(deck))
        .Hold(0x94 + deck, 0x08, down => new ControllerEvent.JogTouch(deck, down))
        .Pads(0x96 + deck, 0x00, 4, deck, PadPage.HotCue)
        .Pads(0x96 + deck, 0x08, 4, deck, PadPage.HotCue, shifted: true)
        .Pads(0x96 + deck, 0x10, 4, deck, PadPage.BeatLoop, jobs: new PadJobOptions { BeatLoopBeats = [1, 2, 4, 8] })
        .Pads(0x96 + deck, 0x18, 4, deck, PadPage.BeatLoop, shifted: true)
        .Pads(0x96 + deck, 0x20, 4, deck, PadPage.PadFx1)
        .Pads(0x96 + deck, 0x28, 4, deck, PadPage.PadFx1, shifted: true)
        .Pads(0x96 + deck, 0x30, 4, deck, PadPage.Sampler)
        .Pads(0x96 + deck, 0x38, 4, deck, PadPage.Sampler, shifted: true)
        .Control(0xB1 + deck, 0x00, v => new ControllerEvent.ChannelVolumeMoved(deck, e.Plain(v)))
        .Control(0xB1 + deck, 0x01, v => new ControllerEvent.FilterMoved(deck, e.Plain(v)))
        .Control(0xB1 + deck, 0x02, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB1 + deck, 0x08, v => new ControllerEvent.TempoMoved(deck, 1.0 - e.Centred(v)))
        .Control(0xB1 + deck, 0x09, v => e.Wheel(deck, v, 8, JogSource.SideRing))
        .Control(0xB1 + deck, 0x0A, v => e.Wheel(deck, v, 8, JogSource.TopPlatter))
        .Control(0xB4 + deck, 0x01, v => new ControllerEvent.FilterMoved(deck, e.Plain(v)))
        .Control(0xB4 + deck, 0x02, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB4 + deck, 0x0A, v => e.Wheel(deck, v, 8, JogSource.TopPlatter))
        .Light(deck, LightFunction.Play, 0x91 + deck, 0x07)
        .Light(deck, LightFunction.TransportCue, 0x91 + deck, 0x06)
        .Light(deck, LightFunction.BeatSync, 0x91 + deck, 0x05)
        .Light(deck, LightFunction.Cue, 0x91 + deck, 0x0C))
    .Hold(0x90, 0x03, down => new ControllerEvent.DeckShift(-1, down))
    .Control(0xB0, 0x00, v => new ControllerEvent.CrossfaderMoved(v / 127.0)));
