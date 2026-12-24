using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Mappings.PartyMix;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

public sealed class PartyMixMappingTests() : HerculesNumarkDeviceTests(new NumarkDjMapping(new PartyMixOptions()),
    new ExpectedMessages { Name = "Party Mix", LightOff = 0x01 }
    .OnBothDecks((e, deck) => e
        .Press(0x90 + deck, 0x00, new ControllerEvent.PlayPressed(deck))
        .Hold(0x90 + deck, 0x01, down => new ControllerEvent.TransportCuePressed(deck, Shifted: false, down))
        .Press(0x90 + deck, 0x02, new ControllerEvent.BeatSyncPressed(deck))
        .Pads(0x94 + deck, 0x14, 4, deck, PadPage.HotCue)
        .Press(0x9F, 0x02 + deck, new ControllerEvent.LoadToDeck(deck))
        .Control(0xB0 + deck, 0x06, v => e.Wheel(deck, v, 6, JogSource.SideRing))
        .Control(0xB0 + deck, 0x09, v => new ControllerEvent.TempoMoved(deck, 1.0 - e.Centred(v)))
        .Control(0xB0 + deck, 0x17, v => new ControllerEvent.TrimMoved(deck, e.Centred(v)))
        .Control(0xB0 + deck, 0x18, v => new ControllerEvent.EqMoved(deck, EqBand.High, e.Centred(v)))
        .Control(0xB0 + deck, 0x19, v => new ControllerEvent.EqMoved(deck, EqBand.Low, e.Centred(v)))
        .Control(0xB0 + deck, 0x1C, v => new ControllerEvent.ChannelVolumeMoved(deck, e.Plain(v)))
        .Light(deck, LightFunction.Play, 0x90 + deck, 0x00)
        .Light(deck, LightFunction.TransportCue, 0x90 + deck, 0x01)
        .Light(deck, LightFunction.BeatSync, 0x90 + deck, 0x02))
    .Hold(0x9F, 0x00, down => down ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased())
    .Control(0xBF, 0x00, v => v == 0 ? null : new ControllerEvent.BrowseRotated(v < 64 ? v : v - 128))
    .Control(0xBF, 0x08, v => new ControllerEvent.CrossfaderMoved(v / 127.0))
    .Control(0xBF, 0x0D, v => new ControllerEvent.HeadphoneMixMoved(v / 127.0)));
