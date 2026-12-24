using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.Ddj800;

/// <summary>The DDJ-800's MIDI numbers, from the maker's published list.
/// <para><b>Experimental: never tried on a real unit.</b> Only PAGE 1 of each pad mode is mapped.</para></summary>
public sealed class Ddj800Options : PioneerDdjOptions
{
    public Ddj800Options()
    {
        DeviceNameMatch = "DDJ-800";

        PadDeck1Channel = 10;
        PadShiftDeck0Channel = 9;
        PadShiftDeck1Channel = 11;

        LoopInNote = 0x10;
        FourBeatNote = 0x14;
        LoopOutNote = 0x11;
        LoopInAdjustNote = 0x4C;
        LoopOutAdjustNote = 0x77;
        ReloopExitNote = 0x4D;
        // Left out: SHIFT + RELOOP (0x50) and CUE/LOOP CALL (0x51, 0x53). The list gives the same three numbers to moving a
        // channel fader with SHIFT held, which would make the playing deck jump.
        MemorySaveNote = 0x3D;
        MemoryDeleteNote = 0x3E;
        KeyLockNote = 0x1A;

        PadModePadFx1Note = 0x1E;
        PadModeBeatJumpNote = 0x20;
        PadModeSamplerNote = 0x22;
        PadModeKeyboardNote = 0x69;
        PadModePadFx2Note = 0x6B;
        PadModeBeatLoopNote = 0x6D;
        PadModeKeyShiftNote = 0x6F;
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
        HeadphoneMixControl = 0x0C;
        BeatFxChannel = 5;
        BeatLeftNote = 0x4A;
        BeatRightNote = 0x4B;
        BeatLeftShiftNote = 0x66;
        BeatRightShiftNote = 0x6B;
        JogSideRingShiftControl = 0x26;
        JogTopPlatterShiftControl = 0x1F;
    }
}
