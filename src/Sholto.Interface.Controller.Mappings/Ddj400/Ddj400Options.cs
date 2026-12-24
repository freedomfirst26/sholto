using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Mappings.Ddj400;

/// <summary>
/// Every raw MIDI wire number <see cref="Ddj400Mapping"/> needs to talk to a Pioneer DDJ-400.
/// <para><b>Experimental: none of this has been tried on a real unit by this project.</b> The numbers are facts taken
/// from the maker's published MIDI message list (v1.00). A number the list left unclear is not here, so its control is
/// not mapped or not lit.</para>
/// <para>Channels are 1-16, as <see cref="MidiManager"/> hands them to mappings.</para>
/// </summary>
public sealed class Ddj400Options
{
    /// <summary>Substring that identifies this controller in /proc/asound/cards. One DDJ-400 owner's Linux kernel log
    /// names the card "DDJ-400" (github.com/fabiodj2/rbtv, docs/12-ddj400.md, section 7); not confirmed by this project.</summary>
    public string DeviceNameMatch { get; set; } = "DDJ-400";

    /// <summary>Substrings that identify the built-in sound card in playback-device and PipeWire sink names.
    /// UNCONFIRMED: assumed from the card's name, no source shows the sink's. If it is wrong the card is not
    /// recognised, and Sholto plays in stereo on the chosen or default output with no headphone cue.</summary>
    public string[] AudioDeviceNameMatches { get; set; } = ["DDJ-400"];

    // --- Channels ----------------------------------------------------------------
    /// <summary>Transport, jog, tempo, EQ, trim, channel fader and pad-mode buttons of each deck.</summary>
    public int Deck0Channel { get; set; } = 1;
    public int Deck1Channel { get; set; } = 2;
    /// <summary>The BEAT ◀ ▶ buttons.</summary>
    public int BeatFxChannel { get; set; } = 5;
    /// <summary>Browse, LOAD, crossfader, filters, headphone mix and MASTER CUE.</summary>
    public int MixerChannel { get; set; } = 7;
    /// <summary>Each deck's pads; with SHIFT the same notes come on the next channel up.</summary>
    public int PadDeck0Channel { get; set; } = 8;
    public int PadShiftDeck0Channel { get; set; } = 9;
    public int PadDeck1Channel { get; set; } = 10;
    public int PadShiftDeck1Channel { get; set; } = 11;

    // --- Deck notes: transport -----------------------------------------------------
    public int DeckShiftNote { get; set; } = 0x3F;
    public int PlayNote { get; set; } = 0x0B;
    /// <summary>SHIFT + PLAY. The DDJ-FLX4 sends another number (0x0E) for this one.</summary>
    public int ShiftPlayNote { get; set; } = 0x47;
    public int TransportCueNote { get; set; } = 0x0C;
    public int ShiftCueNote { get; set; } = 0x48;
    public int HeadphoneCueNote { get; set; } = 0x54;
    /// <summary>BEAT SYNC. The unit sends it when the button is let go, not when it is pressed, because a long press is
    /// a message of its own (0x5C), which has no job in Sholto and is not mapped.</summary>
    public int BeatSyncNote { get; set; } = 0x58;
    /// <summary>SHIFT + BEAT SYNC.</summary>
    public int CycleTempoRangeNote { get; set; } = 0x60;
    /// <summary>A hand on the platter's top, alone and with SHIFT held.</summary>
    public int JogTouchNote { get; set; } = 0x36;
    public int JogTouchShiftNote { get; set; } = 0x67;

    // --- Deck notes: loop section -----------------------------------------------------
    /// <summary>LOOP IN / 4 BEAT: sent at once, and followed by <see cref="FourBeatNote"/> when it is held.</summary>
    public int LoopInNote { get; set; } = 0x10;
    /// <summary>LOOP IN / 4 BEAT held down: toggles a loop of <see cref="FourBeatLoopBars"/>.</summary>
    public int FourBeatNote { get; set; } = 0x14;
    public int LoopOutNote { get; set; } = 0x11;
    public int LoopInAdjustNote { get; set; } = 0x4C;
    public int LoopOutAdjustNote { get; set; } = 0x4E;
    /// <summary>RELOOP / EXIT: ends the running loop, or brings the last one back.</summary>
    public int ReloopExitNote { get; set; } = 0x4D;
    /// <summary>SHIFT + RELOOP / EXIT: jumps to the start of the running loop, or brings the last one back.</summary>
    public int ShiftReloopNote { get; set; } = 0x50;
    public int CallPreviousNote { get; set; } = 0x51;
    public int CallNextNote { get; set; } = 0x53;
    public int MemoryDeleteNote { get; set; } = 0x3E;
    public int MemorySaveNote { get; set; } = 0x3D;
    /// <summary>Length of the 4 BEAT loop: the same four bars as the DDJ-FLX4's 4 BEAT button.</summary>
    public int FourBeatLoopBars { get; set; } = 4;

    // --- Deck notes: pad-mode buttons -----------------------------------------------------
    // The four buttons are HOT CUE, BEAT LOOP, BEAT JUMP and SAMPLER; with SHIFT they are KEYBOARD, PAD FX1, PAD FX2
    // and KEY SHIFT. (On the DDJ-FLX4 the PAD FX1 and BEAT LOOP pages are the other way round.)
    public int PadModeHotCueNote { get; set; } = 0x1B;
    public int PadModeBeatLoopNote { get; set; } = 0x6D;
    public int PadModeBeatJumpNote { get; set; } = 0x20;
    public int PadModeSamplerNote { get; set; } = 0x22;
    public int PadModeKeyboardNote { get; set; } = 0x69;
    public int PadModePadFx1Note { get; set; } = 0x1E;
    public int PadModePadFx2Note { get; set; } = 0x6B;
    public int PadModeKeyShiftNote { get; set; } = 0x6F;

    // --- Pad notes: pad N of a page sends the page's base + N (0-7) ---------------------------
    public int PadHotCueNoteBase { get; set; } = 0x00;
    public int PadFx1NoteBase { get; set; } = 0x10;
    public int PadBeatJumpNoteBase { get; set; } = 0x20;
    public int PadSamplerNoteBase { get; set; } = 0x30;
    public int PadKeyboardNoteBase { get; set; } = 0x40;
    public int PadFx2NoteBase { get; set; } = 0x50;
    public int PadBeatLoopNoteBase { get; set; } = 0x60;
    public int PadKeyShiftNoteBase { get; set; } = 0x70;
    /// <summary>What the pads do, the same as on the DDJ-FLX4.</summary>
    public PadJobOptions PadJobs { get; set; } = new();

    // --- Mixer-channel and BEAT ◀ ▶ notes ---------------------------------------------------
    public int BrowsePressNote { get; set; } = 0x41;
    public int LoadDeck0Note { get; set; } = 0x46;
    public int LoadDeck1Note { get; set; } = 0x47;
    public int MasterCueNote { get; set; } = 0x63;
    public int BeatLeftNote { get; set; } = 0x4A;
    public int BeatRightNote { get; set; } = 0x4B;
    /// <summary>The same buttons with SHIFT held.</summary>
    public int BeatLeftShiftNote { get; set; } = 0x66;
    public int BeatRightShiftNote { get; set; } = 0x6B;

    // --- Controls: 14-bit pairs, of which only the MSB (here) is read ---------------------------
    /// <summary>Tempo slider: 0 at the "-" end.</summary>
    public int TempoControl { get; set; } = 0x00;
    public int TrimControl { get; set; } = 0x04;
    public int EqHighControl { get; set; } = 0x07;
    public int EqMidControl { get; set; } = 0x0B;
    public int EqLowControl { get; set; } = 0x0F;
    public int ChannelVolumeControl { get; set; } = 0x13;
    public int CrossfaderControl { get; set; } = 0x1F;
    public int HeadphoneMixControl { get; set; } = 0x0C;
    public int FilterDeck0Control { get; set; } = 0x17;
    public int FilterDeck1Control { get; set; } = 0x18;

    // --- Controls: browse and jog (relative) ------------------------------------------------------
    public int BrowseRotateControl { get; set; } = 0x40;
    public int JogSideRingControl { get; set; } = 0x21;
    /// <summary>The platter's top in vinyl mode, which the unit itself has no way to switch off.</summary>
    public int JogTopPlatterControl { get; set; } = 0x22;
    /// <summary>The platter's top with vinyl mode off, in case another program left it off: it then bends like the ring.</summary>
    public int JogTopPlatterVinylOffControl { get; set; } = 0x23;
    /// <summary>The platter's top with SHIFT held.</summary>
    public int JogTopPlatterShiftControl { get; set; } = 0x29;
    /// <summary>The jog value that means no movement.</summary>
    public int JogCenter { get; set; } = 64;

    // --- Lights: a control's own message sent back -----------------------------------------------
    public int NoteOnStatusBase { get; set; } = 0x90;
    /// <summary>Track-loaded light: this status, with the deck's index as the note.</summary>
    public int TrackLoadedLightStatus { get; set; } = 0x9F;
    public byte LightOnVelocity { get; set; } = 0x7F;
    public byte LightOffVelocity { get; set; } = 0x00;
}
