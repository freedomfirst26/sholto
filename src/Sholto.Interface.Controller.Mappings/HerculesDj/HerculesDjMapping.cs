using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Mappings.HerculesDj;

/// <summary>
/// The mapping of the Hercules DJControl units, <b>never tried on a real one</b>. They speak one language, so this class
/// holds the translation once and each device is a set of numbers: a class derived from <see cref="HerculesDjOptions"/>.
/// <para>Unlike a Pioneer unit, SHIFT moves a deck's messages to another channel and keeps their numbers, and a pad's note
/// goes up by eight.</para>
/// <para>Left out on purpose:</para>
/// <list type="bullet">
/// <item>the MASTER cue button and the MASTER and HEADPHONE knobs: the unit's own sound card acts on them;</item>
/// <item>VINYL, SLIP, QUANTIZE, ASSISTANT, the FX section and the slicer pads: Sholto has no job for them, so the wheel
/// always scratches;</item>
/// <item>the level meters and the beat-match guide lights stay dark: their messages are known, their scale is not;</item>
/// <item>nothing is sent at start-up. A message that asks for the position of every knob exists (B0 7F 7F: in the maker's
/// list for the Inpulse 200, and in Mixxx for all four), but a knob is read from its first move without it;</item>
/// <item>the unit is never told to change pad page: whether it can be is unknown. Each page's pads have their own notes, so
/// the pads are right on whichever page the unit is.</item>
/// </list>
/// </summary>
public sealed class HerculesDjMapping : IControllerMapping
{
    private const int PadPageCount = 8;
    private const int BothDecks = -1;
    private const double MaxValue = 127.0;

    private readonly HerculesDjOptions _o;
    private readonly PadJobs _padJobs;
    private readonly CentreDetentScale _centred = new();
    private readonly SignedStep _step = new();

    public HerculesDjMapping(HerculesDjOptions options)
    {
        _o = options;
        _padJobs = new PadJobs(_o.PadJobs);
    }

    public string DeviceNameMatch => _o.DeviceNameMatch;

    public IReadOnlyList<string> AudioDeviceNameMatches => _o.AudioDeviceNameMatches;

    public bool IsExperimental => true;

    // --- Input: notes ------------------------------------------------------------

    public ControllerEvent? Translate(NoteEvent msg)
    {
        if (msg.Channel == _o.Deck0Channel) return TranslateDeckNote(0, msg);
        if (msg.Channel == _o.Deck1Channel) return TranslateDeckNote(1, msg);
        if (msg.Channel == _o.ShiftDeck0ButtonChannel) return TranslateShiftedNote(0, msg);
        if (msg.Channel == _o.ShiftDeck1ButtonChannel) return TranslateShiftedNote(1, msg);
        if (msg.Channel == _o.PadDeck0Channel) return TranslatePad(0, msg);
        if (msg.Channel == _o.PadDeck1Channel) return TranslatePad(1, msg);
        return msg.Channel == _o.GlobalChannel ? TranslateGlobalNote(msg) : null;
    }

    private ControllerEvent? TranslateDeckNote(int deck, NoteEvent msg)
    {
        // Held controls: both edges matter.
        if (msg.Key == _o.DeckShiftNote) return new ControllerEvent.DeckShift(deck, msg.IsDown);
        if (msg.Key == _o.JogTouchNote) return new ControllerEvent.JogTouch(deck, msg.IsDown);
        if (msg.Key == _o.CueNote) return new ControllerEvent.TransportCuePressed(deck, Shifted: false, msg.IsDown);

        if (!msg.IsDown) return null;
        if (msg.Key == _o.PlayNote) return new ControllerEvent.PlayPressed(deck);
        if (msg.Key == _o.SyncNote) return new ControllerEvent.BeatSyncPressed(deck);
        if (msg.Key == _o.HeadphoneCueNote) return new ControllerEvent.CueToggle(deck);
        if (msg.Key == _o.LoadNote) return new ControllerEvent.LoadToDeck(deck);
        if (msg.Key == _o.LoopInNote) return new ControllerEvent.LoopIn(deck);
        if (msg.Key == _o.LoopOutNote) return new ControllerEvent.LoopOut(deck);
        if (msg.Key == _o.FourBeatNote) return new ControllerEvent.BeatLoopToggle(deck, _o.FourBeatLoopBars);
        if (msg.Key == _o.ReloopExitNote) return new ControllerEvent.Reloop(deck, ExitsRunningLoop: true);

        for (int page = 0; page < PadPageCount; page++)
            if (msg.Key == PadModeNote((PadPage)page))
                return new ControllerEvent.PadPageSelected(deck, (PadPage)page);
        return null;
    }

    private ControllerEvent? TranslateShiftedNote(int deck, NoteEvent msg)
    {
        // The same hand on the same wheel, so one that lands before SHIFT and lifts during it lets go.
        if (msg.Key == _o.JogTouchNote) return new ControllerEvent.JogTouch(deck, msg.IsDown);
        // CUE too: pressed before SHIFT and let go during it, its release comes on this channel.
        if (msg.Key == _o.CueNote) return new ControllerEvent.TransportCuePressed(deck, Shifted: true, msg.IsDown);

        if (!msg.IsDown) return null;
        if (msg.Key == _o.PlayNote) return new ControllerEvent.ShiftPlayPressed(deck);
        if (msg.Key == _o.SyncNote) return new ControllerEvent.CycleTempoRange(deck);
        if (msg.Key == _o.ShiftCallPreviousNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Previous);
        if (msg.Key == _o.ShiftCallNextNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Next);
        if (msg.Key == _o.ShiftLoopInAdjustNote) return new ControllerEvent.LoopAdjust(deck, LoopEdge.In);
        if (msg.Key == _o.ShiftLoopOutAdjustNote) return new ControllerEvent.LoopAdjust(deck, LoopEdge.Out);
        if (msg.Key == _o.ShiftFourBeatNote) return new ControllerEvent.BeatLoopToggle(deck, _o.FourBeatLoopBars);
        return null;
    }

    private ControllerEvent? TranslatePad(int deck, NoteEvent msg)
    {
        for (int i = 0; i < PadPageCount; i++)
        {
            var page = (PadPage)i;
            int noteBase = PadNoteBase(page);
            if (noteBase < 0) continue;
            int pad = msg.Key - noteBase;
            if ((uint)pad < (uint)_o.PadsPerPage) return _padJobs.Translate(deck, page, pad, shifted: false, msg.IsDown);
            pad -= _o.PadShiftNoteOffset;
            if ((uint)pad < (uint)_o.PadsPerPage) return _padJobs.Translate(deck, page, pad, shifted: true, msg.IsDown);
        }
        return null;
    }

    private ControllerEvent? TranslateGlobalNote(NoteEvent msg)
    {
        if (msg.Key == _o.SharedShiftNote) return new ControllerEvent.DeckShift(BothDecks, msg.IsDown);
        if (msg.Key == _o.BrowsePressNote)
            return msg.IsDown ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased();
        return null;
    }

    // --- Input: knobs, faders and wheels --------------------------------------------

    public ControllerEvent? Translate(CcEvent msg)
    {
        if (msg.Channel == _o.Deck0Channel) return TranslateDeckControl(0, msg);
        if (msg.Channel == _o.Deck1Channel) return TranslateDeckControl(1, msg);
        if (msg.Channel == _o.ShiftDeck0ControlChannel) return TranslateShiftedControl(0, msg);
        if (msg.Channel == _o.ShiftDeck1ControlChannel) return TranslateShiftedControl(1, msg);
        if (msg.Channel != _o.GlobalChannel) return null;
        if (msg.Control == _o.CrossfaderControl) return new ControllerEvent.CrossfaderMoved(msg.Value / MaxValue);
        if (msg.Control != _o.BrowseRotateControl) return null;
        int steps = _step.ToDelta(msg.Value);
        return steps == 0 ? null : new ControllerEvent.BrowseRotated(steps);
    }

    private ControllerEvent? TranslateShiftedControl(int deck, CcEvent msg) =>
        Array.IndexOf(_o.ShiftedControls, msg.Control) < 0 ? null : TranslateDeckControl(deck, msg);

    private ControllerEvent? TranslateDeckControl(int deck, CcEvent msg)
    {
        if (msg.Control == _o.JogTopControl) return Turn(deck, msg.Value, JogSource.TopPlatter);
        if (msg.Control == _o.JogEdgeControl) return Turn(deck, msg.Value, JogSource.SideRing);
        if (msg.Control == _o.ChannelVolumeControl) return new ControllerEvent.ChannelVolumeMoved(deck, msg.Value / MaxValue);
        if (msg.Control == _o.FilterControl) return new ControllerEvent.FilterMoved(deck, msg.Value / MaxValue);
        if (msg.Control == _o.TrimControl) return new ControllerEvent.TrimMoved(deck, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqHighControl) return new ControllerEvent.EqMoved(deck, EqBand.High, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqMidControl) return new ControllerEvent.EqMoved(deck, EqBand.Mid, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqLowControl) return new ControllerEvent.EqMoved(deck, EqBand.Low, _centred.ToUnit(msg.Value));
        if (msg.Control != _o.TempoControl) return null;
        double position = _centred.ToUnit(msg.Value);
        return new ControllerEvent.TempoMoved(deck, _o.TempoZeroIsFast ? 1.0 - position : position);
    }

    private ControllerEvent? Turn(int deck, int value, JogSource source)
    {
        int steps = _step.ToDelta(value);
        return steps == 0 ? null : new ControllerEvent.JogRotated(deck, steps * _o.JogTicksPerStep, source);
    }

    // --- Output: lights ----------------------------------------------------------------

    public byte[]? RenderLight(ControllerLight light, bool on)
    {
        if (light.Deck is not (0 or 1)) return null;
        int note = light.Function switch
        {
            LightFunction.Play => _o.PlayNote,
            LightFunction.TransportCue => _o.CueNote,
            LightFunction.Cue => _o.HeadphoneCueNote,
            LightFunction.BeatSync => _o.SyncNote,
            LightFunction.LoopIn => _o.LoopInNote,
            LightFunction.LoopOut => _o.LoopOutNote,
            _ => HerculesDjOptions.None,   // the pad-mode buttons light themselves
        };
        return Light(light.Deck == 0 ? _o.Deck0Channel : _o.Deck1Channel, note, on ? _o.LightOnVelocity : _o.LightOffVelocity);
    }

    public byte[]? RenderPadLight(int deck, PadPage page, int pad, PadLight light)
    {
        if (deck is not (0 or 1) || (uint)pad >= (uint)_o.PadsPerPage) return null;
        int noteBase = PadNoteBase(page);
        return noteBase < 0
            ? null
            : Light(deck == 0 ? _o.PadDeck0Channel : _o.PadDeck1Channel, noteBase + pad,
                light == PadLight.On ? _o.PadLightOnVelocity : _o.LightOffVelocity);
    }

    private byte[]? Light(int channel, int note, byte velocity) =>
        note < 0 ? null : [(byte)(_o.NoteOnStatusBase + channel - 1), (byte)note, velocity];

    /// <summary>The note of the button that selects a page, or a negative number for no such button.</summary>
    private int PadModeNote(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadModeHotCueNote,
        PadPage.PadFx1 => _o.PadModePadFx1Note,
        PadPage.BeatJump => _o.PadModeBeatJumpNote,
        PadPage.Sampler => _o.PadModeSamplerNote,
        PadPage.BeatLoop => _o.PadModeBeatLoopNote,
        PadPage.KeyShift => _o.PadModeKeyShiftNote,
        _ => HerculesDjOptions.None,
    };

    /// <summary>The note of a page's first pad, or a negative number for no such page.</summary>
    private int PadNoteBase(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadHotCueNoteBase,
        PadPage.PadFx1 => _o.PadFx1NoteBase,
        PadPage.BeatJump => _o.PadBeatJumpNoteBase,
        PadPage.Sampler => _o.PadSamplerNoteBase,
        PadPage.BeatLoop => _o.PadBeatLoopNoteBase,
        PadPage.KeyShift => _o.PadKeyShiftNoteBase,
        _ => HerculesDjOptions.None,
    };
}
