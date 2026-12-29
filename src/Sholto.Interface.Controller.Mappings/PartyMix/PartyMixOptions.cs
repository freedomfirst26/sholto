using Sholto.Interface.Controller.Mappings.NumarkDj;

namespace Sholto.Interface.Controller.Mappings.PartyMix;

/// <summary>The Numark Party Mix's MIDI numbers. <b>Every one of them comes from Mixxx's mapping alone:</b> no MIDI list by the
/// maker was found.
/// <para><b>Experimental: never tried on a real unit. Not for the Party Mix II, Live or Pro.</b> The unit has no SHIFT, loop
/// buttons, MID or FILTER, and its wheels do not feel a hand, so they nudge and never scratch.</para>
/// <para>The headphone CUE button is not mapped: Mixxx treats it as if the unit itself switched it on and off, so a press may
/// not be sent every time. Mixxx also sends a maker's message at the start (F0 00 01 3F 38 48 F7) and switches the party
/// lights off; what the first does is not known, so neither is sent.</para></summary>
public sealed class PartyMixOptions : NumarkDjOptions
{
    public PartyMixOptions()
    {
        DeviceNameMatch = "Party Mix";
        // No source says which channels of its sound card are the headphones, so none are set up.

        PadsPerDeck = 4;
        PadShiftNoteOffset = 0;
        BrowsePressNote = 0x00;
        TempoZeroIsFast = true;
        TrimControl = 0x17;
        EqHighControl = 0x18;
        EqLowControl = 0x19;
        HeadphoneMixChannel = 16;
        HeadphoneMixControl = 0x0D;
        // Mixxx takes a turn of this wheel for 340 steps, and 2048 / 340 is about 6.
        JogTicksPerStep = 6;
    }
}
