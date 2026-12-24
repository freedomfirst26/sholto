using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Mappings.NumarkDj;

/// <summary>
/// Every raw MIDI wire number <see cref="NumarkDjMapping"/> needs. The defaults are what every mapped Numark unit shares; a
/// control that only some units have is <see cref="None"/> until the device's own class sets it.
/// <para><b>Experimental: none of this has been tried on a real unit by this project, and every number comes from the
/// open-source DJ program Mixxx's mappings alone</b> (read for the numbers only). No MIDI list by the maker was found.</para>
/// <para>Channels are 1-16, as <see cref="MidiManager"/> hands them to mappings.</para>
/// </summary>
public class NumarkDjOptions
{
    /// <summary>No such control, or its message is not clear. No MIDI message carries this number.</summary>
    public const int None = -1;

    /// <summary>The model name that identifies this controller in /proc/asound/cards. UNCONFIRMED: that the card is named
    /// after the model is an assumption. (Two later Party Mix models are, in kernel.org bug 217865.)</summary>
    public string DeviceNameMatch { get; set; } = "";

    /// <summary>Substrings that identify the built-in sound card in playback-device and PipeWire sink names. Empty where no
    /// source says which channels carry the speakers and which the headphones: the card is then an ordinary output, which
    /// plays in stereo with no headphone cue.</summary>
    public string[] AudioDeviceNameMatches { get; set; } = [];

    /// <summary>Sent once after connecting, or empty for nothing.</summary>
    public byte[] StartupMessage { get; set; } = [];

    // --- Channels --------------------------------------------------------------------
    public int Deck0Channel { get; set; } = 1;
    public int Deck1Channel { get; set; } = 2;
    /// <summary>Each deck's pads and loop buttons.</summary>
    public int PadDeck0Channel { get; set; } = 5;
    public int PadDeck1Channel { get; set; } = 6;
    /// <summary>Browse, LOAD and crossfader.</summary>
    public int MixerChannel { get; set; } = 16;
    public int HeadphoneMixChannel { get; set; } = None;

    // --- Deck notes ---------------------------------------------------------------------
    public int PlayNote { get; set; } = 0x00;
    public int CueNote { get; set; } = 0x01;
    public int SyncNote { get; set; } = 0x02;
    public int DeckShiftNote { get; set; } = None;
    public int ShiftPlayNote { get; set; } = None;
    public int ShiftCueNote { get; set; } = None;
    public int HeadphoneCueNote { get; set; } = None;
    /// <summary>A hand on the wheel's top. <see cref="None"/>: the wheel has no such sensor and only nudges.</summary>
    public int JogTouchNote { get; set; } = None;
    public int KeyLockNote { get; set; } = None;
    public int CycleTempoRangeNote { get; set; } = None;

    // --- Loop buttons, on the pad channels --------------------------------------------------
    /// <summary>LOOP: toggles a loop of <see cref="LoopBars"/>. Its light is on while a loop runs.</summary>
    public int LoopNote { get; set; } = None;
    public int ReloopNote { get; set; } = None;
    /// <summary>1/2 and x2: halve and double a running loop; with none running, jump to the previous or next memory cue.</summary>
    public int CallPreviousNote { get; set; } = None;
    public int CallNextNote { get; set; } = None;
    public int LoopInNote { get; set; } = None;
    public int LoopOutNote { get; set; } = None;
    /// <summary>The same four bars as the DDJ-FLX4's 4 BEAT button.</summary>
    public int LoopBars { get; set; } = 4;

    // --- Pads ----------------------------------------------------------------------------------
    /// <summary>Pad N sends this + N, whichever pad mode the unit shows: see <see cref="NumarkDjMapping"/>.</summary>
    public int PadNoteBase { get; set; } = 0x14;
    public int PadsPerDeck { get; set; } = 8;
    /// <summary>How much higher a pad's note is with SHIFT held (0 = the unit has no SHIFT).</summary>
    public int PadShiftNoteOffset { get; set; } = 8;
    public PadJobOptions PadJobs { get; set; } = new();

    // --- Mixer notes -----------------------------------------------------------------------------
    public int LoadDeck0Note { get; set; } = 0x02;
    public int LoadDeck1Note { get; set; } = 0x03;
    public int BrowsePressNote { get; set; } = None;

    // --- Controls: only the MSB (here) of the tempo slider's 14-bit pair is read ---------------------
    public int TempoControl { get; set; } = 0x09;
    /// <summary>True: 0 is the "+" (faster) end. Worked out from Mixxx, which on some units reads the slider the same way
    /// round as the DDJ-400's, whose list puts 0 at the "-" end, and on others the opposite way. UNCONFIRMED.</summary>
    public bool TempoZeroIsFast { get; set; }
    public int TrimControl { get; set; } = None;
    public int EqHighControl { get; set; } = None;
    public int EqMidControl { get; set; } = None;
    public int EqLowControl { get; set; } = None;
    public int FilterControl { get; set; } = None;
    public int ChannelVolumeControl { get; set; } = 0x1C;
    public int CrossfaderControl { get; set; } = 0x08;
    public int HeadphoneMixControl { get; set; } = None;

    // --- Controls: relative, 1 and up clockwise, 127 and down counter-clockwise --------------------------
    public int BrowseRotateControl { get; set; } = 0x00;
    public int JogControl { get; set; } = 0x06;
    /// <summary>How many of Sholto's jog ticks one step of the wheel is. Sholto counts 2048 to a turn, what the DDJ-FLX4 sends;
    /// each device's class says how many steps Mixxx takes a turn for. UNCONFIRMED.</summary>
    public int JogTicksPerStep { get; set; } = 1;

    // --- Lights: a button's own message sent back ---------------------------------------------------------
    public int NoteOnStatusBase { get; set; } = 0x90;
    public bool HeadphoneCueHasLight { get; set; } = true;
    public byte LightOnVelocity { get; set; } = 0x7F;
    /// <summary>1 is dim, not dark: the value Mixxx sends for "off".</summary>
    public byte LightOffVelocity { get; set; } = 0x01;
}
