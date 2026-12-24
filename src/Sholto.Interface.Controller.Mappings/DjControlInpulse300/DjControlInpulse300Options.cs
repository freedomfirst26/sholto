using Sholto.Interface.Controller.Mappings.HerculesDj;

namespace Sholto.Interface.Controller.Mappings.DjControlInpulse300;

/// <summary>The Hercules DJControl Inpulse 300's MIDI numbers, from the maker's published MIDI command list (V 1.2) compared
/// with Mixxx's mapping. They agree on every number mapped here that both give; deck 2's
/// buttons with SHIFT, where they do not, are left out (below).
/// <para><b>Experimental: never tried on a real unit. Not for the Inpulse 300 MK2.</b> From the maker's list alone: SHIFT,
/// LOOP IN held, the LOOP OUT light, and knobs and faders with SHIFT. The jobs of the eight pad modes, the wheel's steps
/// per turn and the tempo slider's direction come from Mixxx alone.
/// Mixxx's manual says the FX pads need the unit's firmware 1.72; older ones send several messages per pad.</para></summary>
public sealed class DjControlInpulse300Options : HerculesDjOptions
{
    public DjControlInpulse300Options()
    {
        DeviceNameMatch = "DJControl Inpulse 300";
        // Mixxx's manual (hardware/controllers/hercules_djcontrol_inpulse_300, "Sound card setup"): a class-compliant
        // four-channel card, MAIN on channels 1-2 and HEADPHONE on 3-4.
        AudioDeviceNameMatches = ["DJControl Inpulse 300 Analog", "DJControl Inpulse 300 Multichannel", "DJControl_Inpulse_300-"];

        // As on the Inpulse 200: the maker's list prints deck 1's channel for deck 2's buttons with SHIFT, Mixxx has 6.
        ShiftDeck1ButtonChannel = None;

        DeckShiftNote = 0x04;
        LoadNote = 0x0D;
        LoopInNote = 0x09;
        LoopOutNote = 0x0A;
        FourBeatNote = 0x0B;
        ShiftCallPreviousNote = 0x09;
        ShiftCallNextNote = 0x0A;
        BrowsePressNote = 0x00;
        BrowseRotateControl = 0x01;
        EqMidControl = 0x03;
        EqHighControl = 0x04;
        TrimControl = 0x05;
        ShiftedControls = [0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x08, 0x09, 0x0A];

        // The modes are, in order: hot cue, roll, slicer, sampler, tone play, FX, slicer loop and beat jump. The slicers have
        // no job in Sholto.
        PadModeHotCueNote = 0x0F;
        PadModeBeatLoopNote = 0x10;
        PadModeSamplerNote = 0x12;
        PadModeKeyShiftNote = 0x13;
        PadModePadFx1Note = 0x14;
        PadModeBeatJumpNote = 0x16;
        PadBeatLoopNoteBase = 0x10;
        PadSamplerNoteBase = 0x30;
        PadKeyShiftNoteBase = 0x40;
        PadFx1NoteBase = 0x50;
        PadBeatJumpNoteBase = 0x70;
    }
}
