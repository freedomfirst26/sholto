using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.Ddj200;

/// <summary>The DDJ-200's MIDI numbers, from the maker's published list.
/// <para><b>Experimental: never tried on a real unit.</b> A small unit: no loop section, browse, LOAD, TRIM or headphone
/// MIX, and one set of pads, which are hot cues.</para></summary>
public sealed class Ddj200Options : PioneerDdjOptions
{
    public Ddj200Options()
    {
        DeviceNameMatch = "DDJ-200";

        PadDeck1Channel = 10;
        PadShiftDeck0Channel = 9;
        PadShiftDeck1Channel = 11;
        PadModeHotCueNote = None;

        MasterCueNote = 0x63;
        JogTopPlatterShiftControl = 0x29;
        TrackLoadedLightStatus = 0x9F;
    }
}
