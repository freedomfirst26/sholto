using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Mappings.HerculesDj;

/// <summary>
/// Every raw MIDI wire number <see cref="HerculesDjMapping"/> needs. The defaults are what every mapped Hercules DJControl
/// shares; a control that only some units have is <see cref="None"/> until the device's own class sets it.
/// <para><b>Experimental: none of this has been tried on a real unit by this project.</b> Each device's class says where
/// its numbers come from: the maker's MIDI command list, the open-source DJ program Mixxx's mapping (read for the numbers
/// only), or both. Where the two disagree the control stays <see cref="None"/>.</para>
/// <para>Channels are 1-16, as <see cref="MidiManager"/> hands them to mappings.</para>
/// </summary>
public class HerculesDjOptions
{
    /// <summary>No such control, or its message is not clear. No MIDI message carries this number.</summary>
    public const int None = -1;

    /// <summary>The model name that identifies this controller in /proc/asound/cards. UNCONFIRMED for every unit: that the
    /// card is named after the model is an assumption.</summary>
    public string DeviceNameMatch { get; set; } = "";

    /// <summary>Substrings that identify the built-in sound card in playback-device and PipeWire sink names. UNCONFIRMED: they
    /// are built from the model name. Each goes one step past the name, so that a unit whose name only starts the same (an
    /// MK2) is not taken.</summary>
    public string[] AudioDeviceNameMatches { get; set; } = [];

    // --- Channels --------------------------------------------------------------------
    /// <summary>Crossfader and browse knob.</summary>
    public int GlobalChannel { get; set; } = 1;
    public int Deck0Channel { get; set; } = 2;
    public int Deck1Channel { get; set; } = 3;
    /// <summary>With SHIFT held a deck's buttons keep their notes and come on a channel of their own.</summary>
    public int ShiftDeck0ButtonChannel { get; set; } = 5;
    public int ShiftDeck1ButtonChannel { get; set; } = 6;
    /// <summary>The same for its wheel, knobs and faders.</summary>
    public int ShiftDeck0ControlChannel { get; set; } = 5;
    public int ShiftDeck1ControlChannel { get; set; } = 6;
    public int PadDeck0Channel { get; set; } = 7;
    public int PadDeck1Channel { get; set; } = 8;

    // --- Deck notes, the same number with SHIFT on the SHIFT channel ---------------------
    /// <summary>SYNC; with SHIFT it changes the tempo range, as on the DDJ-FLX4.</summary>
    public int SyncNote { get; set; } = 0x05;
    public int CueNote { get; set; } = 0x06;
    public int PlayNote { get; set; } = 0x07;
    /// <summary>A hand on the wheel's top.</summary>
    public int JogTouchNote { get; set; } = 0x08;

    // --- Deck notes without SHIFT -------------------------------------------------------
    /// <summary>A deck's own SHIFT button.</summary>
    public int DeckShiftNote { get; set; } = None;
    public int HeadphoneCueNote { get; set; } = 0x0C;
    public int LoadNote { get; set; } = None;
    public int LoopInNote { get; set; } = None;
    public int LoopOutNote { get; set; } = None;
    /// <summary>LOOP IN held down: toggles a loop of <see cref="FourBeatLoopBars"/>.</summary>
    public int FourBeatNote { get; set; } = None;
    /// <summary>Ends the running loop, or brings the last one back.</summary>
    public int ReloopExitNote { get; set; } = None;

    // --- Deck notes that mean something only on the SHIFT channel ---------------------------
    /// <summary>Halve and double a running loop; with none running, jump to the previous or next memory cue.</summary>
    public int ShiftCallPreviousNote { get; set; } = None;
    public int ShiftCallNextNote { get; set; } = None;
    public int ShiftLoopInAdjustNote { get; set; } = None;
    public int ShiftLoopOutAdjustNote { get; set; } = None;
    public int ShiftFourBeatNote { get; set; } = None;

    /// <summary>Length of the loop <see cref="FourBeatNote"/> toggles: the same four bars as the DDJ-FLX4's 4 BEAT button.</summary>
    public int FourBeatLoopBars { get; set; } = 4;

    // --- Global notes ------------------------------------------------------------------------
    /// <summary>One SHIFT button for both decks.</summary>
    public int SharedShiftNote { get; set; } = None;
    public int BrowsePressNote { get; set; } = None;

    // --- Pad-mode buttons (deck notes) and pads -------------------------------------------------
    // One per Sholto pad page, whatever the unit prints on the button that sends it.
    public int PadModeHotCueNote { get; set; } = None;
    public int PadModeBeatLoopNote { get; set; } = None;
    public int PadModeBeatJumpNote { get; set; } = None;
    public int PadModeSamplerNote { get; set; } = None;
    public int PadModePadFx1Note { get; set; } = None;
    public int PadModeKeyShiftNote { get; set; } = None;
    // Pad N of a page sends the page's base + N.
    public int PadHotCueNoteBase { get; set; } = 0x00;
    public int PadBeatLoopNoteBase { get; set; } = None;
    public int PadBeatJumpNoteBase { get; set; } = None;
    public int PadSamplerNoteBase { get; set; } = None;
    public int PadFx1NoteBase { get; set; } = None;
    public int PadKeyShiftNoteBase { get; set; } = None;
    public int PadsPerPage { get; set; } = 8;
    /// <summary>How much higher a pad's note is with SHIFT held.</summary>
    public int PadShiftNoteOffset { get; set; } = 8;
    /// <summary>What the pads do, the same as on the DDJ-FLX4 unless a device's class says otherwise.</summary>
    public PadJobOptions PadJobs { get; set; } = new();

    // --- Controls: where a control is a 14-bit pair only the MSB (here) is read ---------------------
    public int CrossfaderControl { get; set; } = 0x00;
    public int ChannelVolumeControl { get; set; } = 0x00;
    public int FilterControl { get; set; } = 0x01;
    public int EqLowControl { get; set; } = 0x02;
    public int EqMidControl { get; set; } = None;
    public int EqHighControl { get; set; } = None;
    public int TrimControl { get; set; } = None;
    public int TempoControl { get; set; } = 0x08;
    /// <summary>True: 0 is the "+" (faster) end. The maker's lists do not say. It follows from Mixxx, which reads this slider
    /// the opposite way round from the DDJ-400's, whose list puts 0 at the "-" end. UNCONFIRMED.</summary>
    public bool TempoZeroIsFast { get; set; } = true;
    /// <summary>The deck controls that are also known to come on the SHIFT channel; there they do the same as without.</summary>
    public int[] ShiftedControls { get; set; } = [];

    // --- Controls: relative, 1 and up clockwise, 127 and down counter-clockwise --------------------------
    public int BrowseRotateControl { get; set; } = None;
    /// <summary>The wheel turned by its edge.</summary>
    public int JogEdgeControl { get; set; } = 0x09;
    /// <summary>The wheel turned with a hand on its top.</summary>
    public int JogTopControl { get; set; } = 0x0A;
    /// <summary>How many of Sholto's jog ticks one step of the wheel is. Sholto counts 2048 to a turn, what the DDJ-FLX4 sends;
    /// Mixxx takes a turn of these wheels for 248 steps, and 2048 / 248 is about 8. UNCONFIRMED.</summary>
    public int JogTicksPerStep { get; set; } = 8;

    // --- Lights: a button's own message sent back ---------------------------------------------------------
    public int NoteOnStatusBase { get; set; } = 0x90;
    public byte LightOnVelocity { get; set; } = 0x7F;
    public byte LightOffVelocity { get; set; } = 0x00;
    /// <summary>What a lit pad is sent. On a unit with coloured pads it is a colour number.</summary>
    public byte PadLightOnVelocity { get; set; } = 0x7F;
}
