using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.DdjSx3;

/// <summary>The DDJ-SX3's MIDI numbers, from the maker's published list (version 1.00).
/// <para><b>Experimental: never tried on a real unit.</b> Its SYNC sends another number than its relatives' do,
/// and its headphone knobs send nothing. Its pads take colour numbers 1 to 64 only, and the list has no message that lights
/// the pad-mode buttons.</para></summary>
public sealed class DdjSx3Options : PioneerDdjOptions
{
    public DdjSx3Options()
    {
        DeviceNameMatch = "DDJ-SX3";

        PadDeck1Channel = 9;
        PadShiftNoteOffset = 8;
        // The list gives these notes to the SAVED FLIP mode.
        ShiftedHotCuePadsAreClear = false;

        BeatSyncNote = 0x5D;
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
        MasterCueNote = 0x63;
        JogSideRingShiftControl = 0x26;
        JogTopPlatterShiftControl = 0x1F;
        PadModeButtonsHaveLights = false;
        PadLightOnVelocity = 0x40;
        TrackLoadedLightStatus = 0x9B;
    }
}
