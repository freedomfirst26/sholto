using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Mappings.PioneerDdj;

/// <summary>
/// Every raw MIDI wire number <see cref="PioneerDdjMapping"/> needs. The defaults here are the numbers every unit of the
/// family shares; a control that only some units have is <see cref="None"/> until the device's own class sets it, so a
/// device never claims a button its maker's list does not give it.
/// <para><b>Experimental: none of this has been tried on a real unit by this project.</b> The numbers are facts taken
/// from the maker's published MIDI message lists. A number a list left unclear stays <see cref="None"/>, so its control
/// is not mapped or not lit.</para>
/// <para>Channels are 1-16, as <see cref="MidiManager"/> hands them to mappings.</para>
/// </summary>
public class PioneerDdjOptions
{
    /// <summary>No such control, or its message is not clear. No MIDI message carries this number.</summary>
    public const int None = -1;

    /// <summary>The model name that identifies this controller in /proc/asound/cards, matched as a whole name. Unless the
    /// device's class says otherwise this is an UNCONFIRMED assumption: that the card is named after the model.</summary>
    public string DeviceNameMatch { get; set; } = "";

    /// <summary>Substrings that identify the built-in sound card in playback-device and PipeWire sink names. Empty where no
    /// source says which channels carry the speakers and which the headphones: the card is then an ordinary output, which
    /// plays in stereo with no headphone cue.</summary>
    public string[] AudioDeviceNameMatches { get; set; } = [];

    // --- Channels ----------------------------------------------------------------
    /// <summary>Transport, jog, tempo, EQ, trim, channel fader and pad-mode buttons of each deck.</summary>
    public int Deck0Channel { get; set; } = 1;
    public int Deck1Channel { get; set; } = 2;
    /// <summary>The BEAT ◀ ▶ buttons, and the same buttons while a second effect unit is selected.</summary>
    public int BeatFxChannel { get; set; } = None;
    public int BeatFx2Channel { get; set; } = None;
    /// <summary>Browse, LOAD, crossfader, filters, headphone mix and MASTER CUE.</summary>
    public int MixerChannel { get; set; } = 7;
    /// <summary>Each deck's pads. With SHIFT the same notes come on a channel of their own, or, where these are
    /// <see cref="None"/>, on the same channel <see cref="PadShiftNoteOffset"/> higher.</summary>
    public int PadDeck0Channel { get; set; } = 8;
    public int PadShiftDeck0Channel { get; set; } = None;
    public int PadDeck1Channel { get; set; } = None;
    public int PadShiftDeck1Channel { get; set; } = None;

    // --- Deck notes: transport -----------------------------------------------------
    public int DeckShiftNote { get; set; } = 0x3F;
    public int PlayNote { get; set; } = 0x0B;
    /// <summary>SHIFT + PLAY. (The DDJ-FLX4 sends another number, 0x0E.)</summary>
    public int ShiftPlayNote { get; set; } = 0x47;
    public int TransportCueNote { get; set; } = 0x0C;
    public int ShiftCueNote { get; set; } = 0x48;
    public int HeadphoneCueNote { get; set; } = 0x54;
    /// <summary>BEAT SYNC. A long press, where the unit has one, is a message of its own with no job in Sholto.</summary>
    public int BeatSyncNote { get; set; } = 0x58;
    /// <summary>TEMPO RANGE: a button of its own, or SHIFT with the one it is printed under.</summary>
    public int CycleTempoRangeNote { get; set; } = 0x60;
    /// <summary>A hand on the platter's top, alone and with SHIFT held.</summary>
    public int JogTouchNote { get; set; } = 0x36;
    public int JogTouchShiftNote { get; set; } = 0x67;

    /// <summary>MASTER TEMPO / KEY LOCK button: toggles Key lock.</summary>
    public int KeyLockNote { get; set; } = None;
    /// <summary>Buttons that switch one stem of the deck on and off.</summary>
    public int StemDrumsNote { get; set; } = None;
    public int StemVocalsNote { get; set; } = None;
    public int StemInstrumentalNote { get; set; } = None;

    // --- Deck notes: loop section -----------------------------------------------------
    /// <summary>LOOP IN. On a LOOP IN / 4 BEAT button it is sent at once, and followed by <see cref="FourBeatNote"/> when
    /// the button is held.</summary>
    public int LoopInNote { get; set; } = None;
    /// <summary>4 BEAT LOOP, AUTO LOOP, or LOOP IN / 4 BEAT held down: toggles a loop of <see cref="FourBeatLoopBars"/>.</summary>
    public int FourBeatNote { get; set; } = None;
    public int LoopOutNote { get; set; } = None;
    public int LoopInAdjustNote { get; set; } = None;
    public int LoopOutAdjustNote { get; set; } = None;
    /// <summary>RELOOP / EXIT: ends the running loop, or brings the last one back.</summary>
    public int ReloopExitNote { get; set; } = None;
    /// <summary>ACTIVE LOOP / LOOP ACTIVE: jumps to the start of the running loop, or brings the last one back.</summary>
    public int ShiftReloopNote { get; set; } = None;
    /// <summary>CUE/LOOP CALL ◀ ▶, or LOOP 1/2X and 2X: halve and double a running loop, and with none running jump to the
    /// previous or next memory cue.</summary>
    public int CallPreviousNote { get; set; } = None;
    public int CallNextNote { get; set; } = None;
    public int MemoryDeleteNote { get; set; } = None;
    public int MemorySaveNote { get; set; } = None;
    /// <summary>Length of the 4 BEAT loop: the same four bars as the DDJ-FLX4's 4 BEAT button.</summary>
    public int FourBeatLoopBars { get; set; } = 4;

    // --- Deck notes: pad-mode buttons -----------------------------------------------------
    // One per Sholto pad page, whatever the unit prints on the button that sends it.
    public int PadModeHotCueNote { get; set; } = 0x1B;
    public int PadModeBeatLoopNote { get; set; } = None;
    public int PadModeBeatJumpNote { get; set; } = None;
    public int PadModeSamplerNote { get; set; } = None;
    public int PadModeKeyboardNote { get; set; } = None;
    public int PadModePadFx1Note { get; set; } = None;
    public int PadModePadFx2Note { get; set; } = None;
    public int PadModeKeyShiftNote { get; set; } = None;

    // --- Pad notes: pad N of a page sends the page's base + N (0-7) ---------------------------
    public int PadHotCueNoteBase { get; set; } = 0x00;
    public int PadFx1NoteBase { get; set; } = None;
    public int PadBeatJumpNoteBase { get; set; } = None;
    public int PadSamplerNoteBase { get; set; } = None;
    public int PadKeyboardNoteBase { get; set; } = None;
    public int PadFx2NoteBase { get; set; } = None;
    public int PadBeatLoopNoteBase { get; set; } = None;
    public int PadKeyShiftNoteBase { get; set; } = None;
    /// <summary>On a unit whose SHIFT + pad comes on the pad's own channel: how much higher its note is (0 = not so).</summary>
    public int PadShiftNoteOffset { get; set; }
    /// <summary>False where the list gives the SHIFT + HOT CUE pad notes to another pad mode, so that taking them as "delete
    /// this hot cue" could delete one by mistake: they are then ignored.</summary>
    public bool ShiftedHotCuePadsAreClear { get; set; } = true;
    /// <summary>What the pads do, the same as on the DDJ-FLX4.</summary>
    public PadJobOptions PadJobs { get; set; } = new();

    // --- Mixer-channel and BEAT ◀ ▶ notes ---------------------------------------------------
    public int BrowsePressNote { get; set; } = None;
    public int LoadDeck0Note { get; set; } = None;
    public int LoadDeck1Note { get; set; } = None;
    public int MasterCueNote { get; set; } = None;
    public int BeatLeftNote { get; set; } = None;
    public int BeatRightNote { get; set; } = None;
    /// <summary>The same buttons with SHIFT held.</summary>
    public int BeatLeftShiftNote { get; set; } = None;
    public int BeatRightShiftNote { get; set; } = None;

    // --- Controls: 14-bit pairs, of which only the MSB (here) is read ---------------------------
    /// <summary>Tempo slider: 0 at the "-" end.</summary>
    public int TempoControl { get; set; } = 0x00;
    public int TrimControl { get; set; } = None;
    public int EqHighControl { get; set; } = 0x07;
    public int EqMidControl { get; set; } = 0x0B;
    public int EqLowControl { get; set; } = 0x0F;
    public int ChannelVolumeControl { get; set; } = 0x13;
    public int CrossfaderControl { get; set; } = 0x1F;
    public int HeadphoneMixControl { get; set; } = None;
    public int FilterDeck0Control { get; set; } = 0x17;
    public int FilterDeck1Control { get; set; } = 0x18;

    // --- Controls: browse and jog (relative) ------------------------------------------------------
    public int BrowseRotateControl { get; set; } = None;
    public int JogSideRingControl { get; set; } = 0x21;
    /// <summary>The ring with SHIFT held, where that has a number of its own: it does the same as without.</summary>
    public int JogSideRingShiftControl { get; set; } = None;
    /// <summary>The platter's top in vinyl mode.</summary>
    public int JogTopPlatterControl { get; set; } = 0x22;
    /// <summary>The platter's top with vinyl mode off: it then bends like the ring.</summary>
    public int JogTopPlatterVinylOffControl { get; set; } = 0x23;
    /// <summary>The platter's top with SHIFT held.</summary>
    public int JogTopPlatterShiftControl { get; set; } = None;
    /// <summary>The jog value that means no movement.</summary>
    public int JogCenter { get; set; } = 64;

    // --- Lights: a control's own message sent back, where the list says the unit takes it ---
    public int NoteOnStatusBase { get; set; } = 0x90;
    /// <summary>Track-loaded light: this status, with the deck's index as the note.</summary>
    public int TrackLoadedLightStatus { get; set; } = None;
    /// <summary>False where the list gives no message to light these: the unit then lights them itself, or not at all.</summary>
    public bool HeadphoneCueHasLight { get; set; } = true;
    public bool MasterCueHasLight { get; set; } = true;
    public bool PadModeButtonsHaveLights { get; set; } = true;
    public byte LightOnVelocity { get; set; } = 0x7F;
    public byte LightOffVelocity { get; set; } = 0x00;
    /// <summary>What a lit pad is sent. On a unit with coloured pads it is a colour number; which colour is not known.</summary>
    public byte PadLightOnVelocity { get; set; } = 0x7F;
}
