using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.DdjSr2;

/// <summary>The DDJ-SR2's MIDI numbers, from the maker's published list (version 1.00).
/// <para><b>Experimental: never tried on a real unit.</b> The list has no MASTER CUE message, and no message that lights
/// the headphone CUE buttons.</para></summary>
public sealed class DdjSr2Options : PioneerDdjOptions
{
    public DdjSr2Options()
    {
        DeviceNameMatch = "DDJ-SR2";

        PadDeck1Channel = 9;
        PadShiftNoteOffset = 8;
        // The list gives these notes to the SAVED FLIP mode.
        ShiftedHotCuePadsAreClear = false;

        LoopInNote = 0x10;
        LoopOutNote = 0x11;
        FourBeatNote = 0x14;
        ReloopExitNote = 0x4D;
        ShiftReloopNote = 0x50;
        CallPreviousNote = 0x12;
        CallNextNote = 0x13;
        KeyLockNote = 0x1A;

        // Printed ROLL, SLICER, SAMPLER, and with SHIFT CUE LOOP, SAVED LOOP, SLICER LOOP, PITCH PLAY.
        PadModePadFx1Note = 0x1E;
        PadModeBeatJumpNote = 0x20;
        PadModeSamplerNote = 0x22;
        PadModeKeyboardNote = 0x69;
        PadModePadFx2Note = 0x6B;
        PadModeBeatLoopNote = 0x6D;
        PadModeKeyShiftNote = 0x6E;
        PadFx1NoteBase = 0x10;
        PadBeatJumpNoteBase = 0x20;
        PadSamplerNoteBase = 0x30;
        PadKeyboardNoteBase = 0x40;
        PadFx2NoteBase = 0x50;
        PadBeatLoopNoteBase = 0x60;
        PadKeyShiftNoteBase = 0x70;

        BrowsePressNote = 0x41;
        LoadDeck0Note = 0x46;
        LoadDeck1Note = 0x47;
        BrowseRotateControl = 0x40;
        TrimControl = 0x04;
        HeadphoneMixControl = 0x0C;
        JogSideRingShiftControl = 0x26;
        JogTopPlatterShiftControl = 0x1F;
        HeadphoneCueHasLight = false;
        TrackLoadedLightStatus = 0x9B;
    }
}
