using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.DdjFlx10;

/// <summary>The DDJ-FLX10's MIDI numbers, from the maker's published list.
/// <para><b>Experimental: never tried on a real unit.</b> The browse knobs' press is LOAD, so there is no browse press.
/// Only PAGE 1 of each pad mode is mapped. The list has no message that lights MASTER CUE.</para></summary>
public sealed class DdjFlx10Options : PioneerDdjOptions
{
    public DdjFlx10Options()
    {
        DeviceNameMatch = "DDJ-FLX10";

        PadDeck1Channel = 10;
        PadShiftDeck0Channel = 9;
        PadShiftDeck1Channel = 11;

        LoopInNote = 0x10;
        LoopOutNote = 0x11;
        FourBeatNote = 0x14;
        LoopInAdjustNote = 0x4C;
        LoopOutAdjustNote = 0x4D;
        ShiftReloopNote = 0x50;
        CallPreviousNote = 0x51;
        CallNextNote = 0x53;
        MemorySaveNote = 0x3D;
        MemoryDeleteNote = 0x3E;

        // ACTIVE PART: DRUMS, VOCAL, INST.
        StemDrumsNote = 0x0D;
        StemVocalsNote = 0x0E;
        StemInstrumentalNote = 0x0F;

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
        MasterCueHasLight = false;
    }
}
