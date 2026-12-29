using Sholto.Interface.Controller.Mappings.HerculesDj;

namespace Sholto.Interface.Controller.Mappings.DjControlInpulse200;

/// <summary>The Hercules DJControl Inpulse 200's MIDI numbers, from the maker's published MIDI command list (V 1.0) compared
/// with Mixxx's mapping. They agree on every number mapped here that both give; deck 2's
/// buttons with SHIFT, where they do not, are left out (below).
/// <para><b>Experimental: never tried on a real unit. Not for the Inpulse 200 MK2.</b> From the maker's list alone: SHIFT,
/// LOOP IN held, the four pad-mode buttons, the LOOP OUT light, and knobs and faders with SHIFT. The jobs of the four pad
/// modes, the wheel's steps per turn and the tempo slider's direction come from Mixxx alone.
/// Mixxx's manual says the FX pads need the unit's firmware 1.72; older ones send several messages per pad.</para></summary>
public sealed class DjControlInpulse200Options : HerculesDjOptions
{
    public DjControlInpulse200Options()
    {
        DeviceNameMatch = "DJControl Inpulse 200";
        // Mixxx's manual (hardware/controllers/hercules_djcontrol_inpulse_200, "Sound Card Setup"): a class-compliant
        // four-channel card, MASTER on channels 1-2 and HEADPHONE on 3-4.
        AudioDeviceNameMatches = ["DJControl Inpulse 200 Analog", "DJControl Inpulse 200 Multichannel", "DJControl_Inpulse_200-"];

        // The two sources disagree: the maker's list prints deck 1's channel for deck 2's buttons with SHIFT too, Mixxx has
        // them one channel up (6). Deck 1's agree. For deck 2's knobs, faders and wheel the list says 6 as well.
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
        EqHighControl = 0x04;
        TrimControl = 0x05;
        ShiftedControls = [0x00, 0x01, 0x02, 0x04, 0x05, 0x08, 0x09, 0x0A];

        // Four pads and four modes: HOT CUE, ROLL, FX and SAMPLER.
        PadsPerPage = 4;
        PadModeHotCueNote = 0x0F;
        PadModeBeatLoopNote = 0x10;
        PadModePadFx1Note = 0x11;
        PadModeSamplerNote = 0x12;
        PadBeatLoopNoteBase = 0x10;
        PadFx1NoteBase = 0x20;
        PadSamplerNoteBase = 0x30;
        PadJobs.BeatLoopBeats = [1, 2, 4, 8];
    }
}
