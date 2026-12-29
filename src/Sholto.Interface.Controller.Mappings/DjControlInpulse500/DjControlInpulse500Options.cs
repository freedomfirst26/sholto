using Sholto.Interface.Controller.Mappings.HerculesDj;

namespace Sholto.Interface.Controller.Mappings.DjControlInpulse500;

/// <summary>The Hercules DJControl Inpulse 500's MIDI numbers. Which number is which control comes from Mixxx's mapping. The
/// maker's published MIDI command list (2022) was read too and nothing in it contradicts them, but its control names could
/// mostly not be read next to their numbers. It confirms by name SHIFT, the eight pad-mode buttons, the pads, the
/// crossfader and the SHIFT channels of both decks.
/// <para><b>Experimental: never tried on a real unit. Not for an MK2.</b> The four FX buttons, the loop knob's turn (it would
/// jump through the memory cues whenever no loop runs), the crossfader curve switch and LOOP IN held are not mapped.</para></summary>
public sealed class DjControlInpulse500Options : HerculesDjOptions
{
    public DjControlInpulse500Options()
    {
        DeviceNameMatch = "DJControl Inpulse 500";
        // Mixxx's manual (hardware/controllers/hercules_djcontrol_inpulse_500, "Sound card setup"): a class-compliant
        // four-channel card, MAIN on channels 1-2 and HEADPHONE on 3-4.
        AudioDeviceNameMatches = ["DJControl Inpulse 500 Analog", "DJControl Inpulse 500 Multichannel", "DJControl_Inpulse_500-"];

        DeckShiftNote = 0x04;
        LoadNote = 0x0D;
        LoopInNote = 0x09;
        LoopOutNote = 0x0A;
        ShiftLoopInAdjustNote = 0x09;
        ShiftLoopOutAdjustNote = 0x0A;
        // The loop knob pressed.
        ReloopExitNote = 0x2C;
        ShiftFourBeatNote = 0x2C;
        BrowsePressNote = 0x00;
        BrowseRotateControl = 0x01;
        EqMidControl = 0x03;
        EqHighControl = 0x04;
        TrimControl = 0x05;
        ShiftedControls = [0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x08, 0x09, 0x0A];
        // Mixxx takes a turn of this wheel for 720 steps, and 2048 / 720 is about 3.
        JogTicksPerStep = 3;

        // The modes are, in order: hot cue, loop, slicer, sampler, tone play, roll, FX and beat jump. Slicer and roll have no
        // job in Sholto.
        PadModeHotCueNote = 0x0F;
        PadModeBeatLoopNote = 0x10;
        PadModeSamplerNote = 0x12;
        PadModeKeyShiftNote = 0x13;
        PadModePadFx1Note = 0x15;
        PadModeBeatJumpNote = 0x16;
        PadBeatLoopNoteBase = 0x10;
        PadSamplerNoteBase = 0x30;
        PadKeyShiftNoteBase = 0x40;
        PadFx1NoteBase = 0x60;
        PadBeatJumpNoteBase = 0x70;
    }
}
