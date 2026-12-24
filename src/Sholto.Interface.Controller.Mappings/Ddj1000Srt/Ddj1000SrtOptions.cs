using Sholto.Interface.Controller.Mappings.PioneerDdj;

namespace Sholto.Interface.Controller.Mappings.Ddj1000Srt;

/// <summary>The DDJ-1000SRT's MIDI numbers, from the maker's published list.
/// <para><b>Experimental: never tried on a real unit.</b> The browse knobs' press is LOAD, so there is no browse press.
/// The list has no message that lights the headphone CUE and MASTER CUE buttons.</para></summary>
public sealed class Ddj1000SrtOptions : PioneerDdjOptions
{
    public Ddj1000SrtOptions()
    {
        DeviceNameMatch = "DDJ-1000SRT";

        PadDeck1Channel = 9;
        PadShiftNoteOffset = 8;

        // LOOP 1/2X and 2X are SHIFT with LOOP IN and OUT.
        LoopInNote = 0x10;
        LoopOutNote = 0x11;
        FourBeatNote = 0x14;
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
        HeadphoneCueHasLight = false;
        MasterCueHasLight = false;
    }
}
