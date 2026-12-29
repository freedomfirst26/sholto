using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.Ddj400;

/// <summary>
/// The Pioneer DDJ-400's MIDI numbers, from the maker's published MIDI message list (v1.00).
/// <para><b>Experimental: none of this has been tried on a real unit by this project.</b> The unit cannot switch its vinyl
/// mode off, and it sends BEAT SYNC when the button is let go, not when it is pressed, because a long press is a message of
/// its own (0x5C).</para>
/// </summary>
public sealed class Ddj400Options : PioneerDdjOptions
{
    public Ddj400Options()
    {
        // One DDJ-400 owner's Linux kernel log names the card "DDJ-400" (github.com/fabiodj2/rbtv, docs/12-ddj400.md,
        // section 7); not confirmed by this project.
        DeviceNameMatch = "DDJ-400";
        // UNCONFIRMED: assumed from the card's name, no source shows the sink's. If it is wrong the card is not recognised, and
        // Sholto plays in stereo on the chosen or default output with no headphone cue.
        AudioDeviceNameMatches = ["DDJ-400"];

        PadDeck1Channel = 10;
        PadShiftDeck0Channel = 9;
        PadShiftDeck1Channel = 11;

        LoopInNote = 0x10;
        FourBeatNote = 0x14;
        LoopOutNote = 0x11;
        LoopInAdjustNote = 0x4C;
        LoopOutAdjustNote = 0x4E;
        ReloopExitNote = 0x4D;
        ShiftReloopNote = 0x50;
        CallPreviousNote = 0x51;
        CallNextNote = 0x53;
        MemoryDeleteNote = 0x3E;
        MemorySaveNote = 0x3D;

        // The four buttons are HOT CUE, BEAT LOOP, BEAT JUMP and SAMPLER; with SHIFT they are KEYBOARD, PAD FX1, PAD FX2 and
        // KEY SHIFT. (On the DDJ-FLX4 the PAD FX1 and BEAT LOOP pages are the other way round.)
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
        JogTopPlatterShiftControl = 0x29;
        TrackLoadedLightStatus = 0x9F;
    }
}
