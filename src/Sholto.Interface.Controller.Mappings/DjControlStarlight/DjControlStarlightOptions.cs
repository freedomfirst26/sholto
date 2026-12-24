using Sholto.Interface.Controller.Mappings.HerculesDj;

namespace Sholto.Interface.Controller.Mappings.DjControlStarlight;

/// <summary>The Hercules DJControl Starlight's MIDI numbers. <b>Every one of them comes from Mixxx's mapping alone:</b> no MIDI
/// list by the maker was found.
/// <para><b>Experimental: never tried on a real unit.</b> The unit has no browse knob, LOAD, loop buttons or TRIM, and one EQ
/// knob (bass) per deck. Its pad-mode buttons are in no source, so the page on screen does not follow them; the pads are
/// right all the same. SHIFT with a headphone CUE button is not mapped, and neither is the light of the base.</para></summary>
public sealed class DjControlStarlightOptions : HerculesDjOptions
{
    public DjControlStarlightOptions()
    {
        DeviceNameMatch = "DJControl Starlight";
        // Mixxx's manual (hardware/controllers/hercules_djcontrol_starlight, "Sound card setup"): a class-compliant
        // four-channel card, main on channels 1-2 and headphones on 3-4.
        AudioDeviceNameMatches = ["DJControl Starlight Analog", "DJControl Starlight Multichannel", "DJControl_Starlight-"];

        SharedShiftNote = 0x03;
        ShiftedControls = [0x01, 0x02, 0x0A];

        // Four pads and four modes: hot cue, loop, FX and sampler.
        PadsPerPage = 4;
        PadBeatLoopNoteBase = 0x10;
        PadFx1NoteBase = 0x20;
        PadSamplerNoteBase = 0x30;
        PadJobs.BeatLoopBeats = [1, 2, 4, 8];
    }
}
