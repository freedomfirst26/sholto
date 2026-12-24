using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.DdjSb3;

/// <summary>The DDJ-SB3's MIDI numbers, from the maker's published list (ver. 1.00).
/// <para><b>Experimental: never tried on a real unit.</b> Its FX FADE and PAD SCRATCH pads are not mapped: the unit is
/// reported to play whole routines of fader and jog messages by itself there.</para></summary>
public sealed class DdjSb3Options : PioneerDdjOptions
{
    public DdjSb3Options()
    {
        DeviceNameMatch = "DDJ-SB3";

        PadDeck1Channel = 9;
        PadShiftNoteOffset = 8;

        // LOOP IN and OUT are SHIFT with the 1/2X and 2X buttons.
        FourBeatNote = 0x14;
        ReloopExitNote = 0x50;
        CallPreviousNote = 0x12;
        CallNextNote = 0x13;
        LoopInNote = 0x61;
        LoopOutNote = 0x62;
        KeyLockNote = 0x1A;

        // Printed BEAT JUMP, ROLL, SLICER (all with SHIFT) and SAMPLER.
        PadModeBeatJumpNote = 0x69;
        PadModePadFx1Note = 0x6B;
        PadModeBeatLoopNote = 0x6D;
        PadModeSamplerNote = 0x22;
        PadBeatJumpNoteBase = 0x40;
        PadFx1NoteBase = 0x50;
        PadBeatLoopNoteBase = 0x60;
        PadSamplerNoteBase = 0x30;

        BrowsePressNote = 0x41;
        LoadDeck0Note = 0x46;
        LoadDeck1Note = 0x47;
        BrowseRotateControl = 0x40;
        TrimControl = 0x04;
        MasterCueNote = 0x5B;
        JogSideRingShiftControl = 0x26;
        JogTopPlatterShiftControl = 0x1F;
    }
}
