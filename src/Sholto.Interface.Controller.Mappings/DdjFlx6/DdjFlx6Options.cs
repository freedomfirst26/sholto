using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.DdjFlx6;

/// <summary>The DDJ-FLX6's MIDI numbers, from the maker's published list.
/// <para><b>Experimental: never tried on a real unit.</b> The DDJ-FLX6-GT is assumed to be the same unit in another finish:
/// its name matches too, and no list of its own was found.</para></summary>
public sealed class DdjFlx6Options : PioneerDdjOptions
{
    public DdjFlx6Options()
    {
        DeviceNameMatch = "DDJ-FLX6";

        PadDeck1Channel = 10;
        PadShiftDeck0Channel = 9;
        PadShiftDeck1Channel = 11;

        LoopInNote = 0x10;
        FourBeatNote = 0x14;
        LoopOutNote = 0x11;
        LoopInAdjustNote = 0x4C;
        LoopOutAdjustNote = 0x77;
        ReloopExitNote = 0x4D;
        ShiftReloopNote = 0x50;
        CallPreviousNote = 0x51;
        CallNextNote = 0x53;
        MemorySaveNote = 0x3D;
        MemoryDeleteNote = 0x3E;

        // SHIFT + PAD FX (KEY SHIFT) and SHIFT + SAMPLER (SP. SCRATCH) are left out: the list contradicts itself on which of
        // 0x6B and 0x6F is which. The KEY SHIFT pads themselves are clear.
        PadModePadFx1Note = 0x1E;
        PadModeBeatJumpNote = 0x20;
        PadModeSamplerNote = 0x22;
        PadModeKeyboardNote = 0x69;
        PadModeBeatLoopNote = 0x6D;
        PadFx1NoteBase = 0x10;
        PadBeatJumpNoteBase = 0x20;
        PadSamplerNoteBase = 0x30;
        PadKeyboardNoteBase = 0x40;
        PadBeatLoopNoteBase = 0x60;
        PadKeyShiftNoteBase = 0x50;

        BrowsePressNote = 0x41;
        LoadDeck0Note = 0x46;
        LoadDeck1Note = 0x47;
        BrowseRotateControl = 0x40;
        TrimControl = 0x04;
        MasterCueNote = 0x63;
        HeadphoneMixControl = 0x0C;
        BeatFxChannel = 5;
        BeatFx2Channel = 6;
        BeatLeftNote = 0x06;
        BeatRightNote = 0x07;
        BeatLeftShiftNote = 0x66;
        BeatRightShiftNote = 0x6B;
        JogSideRingShiftControl = 0x26;
        JogTopPlatterShiftControl = 0x29;
    }
}
