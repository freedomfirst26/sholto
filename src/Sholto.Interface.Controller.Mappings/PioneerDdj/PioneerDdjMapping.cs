using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Mappings.PioneerDdj;

/// <summary>
/// The mapping of every Pioneer DJ controller that was added from the maker's published MIDI list and <b>never tried on a
/// real unit</b>. The units speak nearly the same language, so this class holds the translation once and each device is a
/// set of numbers: a class derived from <see cref="PioneerDdjOptions"/>. A number that is
/// <see cref="PioneerDdjOptions.None"/> is a control the unit does not have, or whose message is not clear.
/// <para>On a four-deck unit only decks 1 and 2 are mapped. Decks 3 and 4 have MIDI channels of their own, which match
/// nothing here, so while a side is switched to deck 3 or 4 its controls do nothing.</para>
/// <para>Left out on purpose, because the sources do not settle them:</para>
/// <list type="bullet">
/// <item>the level meters stay dark: their message is known, their scale is not, or not for every unit;</item>
/// <item>nothing is sent at start-up: the only known start-up messages come from third-party mappings;</item>
/// <item>the unit is never told to change pad page (<see cref="IControllerMapping.RenderPadMode"/>): whether it can be
/// is unknown. Each page's pads have their own notes, so the pads are right on whichever page the unit is.</item>
/// </list>
/// </summary>
public class PioneerDdjMapping : IControllerMapping
{
    private const int PadsPerPage = 8;
    private const int PadPageCount = 8;
    private const int NoDeck = -1;
    private const int KeyLockPad = 0;    // KEY SHIFT pad 1, the pad a key lock button stands in for
    // Stem groups, as ControllerEvent.StemToggle numbers them.
    private const int Drums = 0;
    private const int Vocals = 1;
    private const int Instrumental = 2;
    private const double MaxValue = 127.0;

    private readonly PioneerDdjOptions _o;
    private readonly PadJobs _padJobs;
    private readonly CentreDetentScale _centred = new();

    public PioneerDdjMapping(PioneerDdjOptions options)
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
        if (msg.Channel == _o.PadDeck0Channel) return TranslatePad(0, shifted: false, msg);
        if (msg.Channel == _o.PadDeck1Channel) return TranslatePad(1, shifted: false, msg);
        if (msg.Channel == _o.PadShiftDeck0Channel) return TranslatePad(0, shifted: true, msg);
        if (msg.Channel == _o.PadShiftDeck1Channel) return TranslatePad(1, shifted: true, msg);
        if (msg.Channel == _o.MixerChannel) return TranslateMixerNote(msg);
        if (msg.Channel == _o.BeatFxChannel || msg.Channel == _o.BeatFx2Channel) return TranslateBeatArrow(msg);
        return null;
    }

    private ControllerEvent? TranslateDeckNote(int deck, NoteEvent msg)
    {
        // Held controls: both edges matter.
        if (msg.Key == _o.DeckShiftNote) return new ControllerEvent.DeckShift(deck, msg.IsDown);
        // Both notes are the same hand on the same platter, so one that lands before SHIFT and lifts during it lets go.
        if (msg.Key == _o.JogTouchNote || msg.Key == _o.JogTouchShiftNote) return new ControllerEvent.JogTouch(deck, msg.IsDown);
        // CUE too: with SHIFT down it has its own note, also when it was pressed before SHIFT and is only let go now.
        if (msg.Key == _o.TransportCueNote || msg.Key == _o.ShiftCueNote)
            return new ControllerEvent.TransportCuePressed(deck, Shifted: msg.Key == _o.ShiftCueNote, msg.IsDown);

        // Everything else acts on its press only. BEAT SYNC too: where a long press has its own message, the "press" one may
        // come on release.
        if (!msg.IsDown) return null;
        if (msg.Key == _o.PlayNote) return new ControllerEvent.PlayPressed(deck);
        if (msg.Key == _o.ShiftPlayNote) return new ControllerEvent.ShiftPlayPressed(deck);
        if (msg.Key == _o.HeadphoneCueNote) return new ControllerEvent.CueToggle(deck);
        if (msg.Key == _o.BeatSyncNote) return new ControllerEvent.BeatSyncPressed(deck);
        if (msg.Key == _o.CycleTempoRangeNote) return new ControllerEvent.CycleTempoRange(deck);
        if (msg.Key == _o.KeyLockNote) return new ControllerEvent.KeyShiftPad(deck, KeyLockPad, Pressed: true);
        if (msg.Key == _o.StemDrumsNote) return new ControllerEvent.StemToggle(deck, Drums);
        if (msg.Key == _o.StemVocalsNote) return new ControllerEvent.StemToggle(deck, Vocals);
        if (msg.Key == _o.StemInstrumentalNote) return new ControllerEvent.StemToggle(deck, Instrumental);

        if (msg.Key == _o.LoopInNote) return new ControllerEvent.LoopIn(deck);
        if (msg.Key == _o.FourBeatNote) return new ControllerEvent.BeatLoopToggle(deck, _o.FourBeatLoopBars);
        if (msg.Key == _o.LoopOutNote) return new ControllerEvent.LoopOut(deck);
        if (msg.Key == _o.LoopInAdjustNote) return new ControllerEvent.LoopAdjust(deck, LoopEdge.In);
        if (msg.Key == _o.LoopOutAdjustNote) return new ControllerEvent.LoopAdjust(deck, LoopEdge.Out);
        if (msg.Key == _o.ReloopExitNote) return new ControllerEvent.Reloop(deck, ExitsRunningLoop: true);
        if (msg.Key == _o.ShiftReloopNote) return new ControllerEvent.Reloop(deck);
        if (msg.Key == _o.CallPreviousNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Previous);
        if (msg.Key == _o.CallNextNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Next);
        if (msg.Key == _o.MemoryDeleteNote) return new ControllerEvent.MemoryDelete(deck);
        if (msg.Key == _o.MemorySaveNote) return new ControllerEvent.MemorySave(deck);

        for (int page = 0; page < PadPageCount; page++)
            if (msg.Key == PadModeNote((PadPage)page))
                return new ControllerEvent.PadPageSelected(deck, (PadPage)page);
        return null;
    }

    /// <summary>A pad with SHIFT comes either on the next channel up (<paramref name="shifted"/>) or, on the same
    /// channel, as a note <see cref="PioneerDdjOptions.PadShiftNoteOffset"/> higher.</summary>
    private ControllerEvent? TranslatePad(int deck, bool shifted, NoteEvent msg)
    {
        for (int i = 0; i < PadPageCount; i++)
        {
            var page = (PadPage)i;
            int noteBase = PadNoteBase(page);
            if (noteBase < 0) continue;
            int pad = msg.Key - noteBase;
            if ((uint)pad < PadsPerPage) return TranslatePad(deck, page, pad, shifted, msg.IsDown);
            if (_o.PadShiftNoteOffset > 0 && (uint)(pad - _o.PadShiftNoteOffset) < PadsPerPage)
                return TranslatePad(deck, page, pad - _o.PadShiftNoteOffset, shifted: true, msg.IsDown);
        }
        return null;
    }

    private ControllerEvent? TranslatePad(int deck, PadPage page, int pad, bool shifted, bool isDown) =>
        shifted && isDown && page == PadPage.HotCue && !_o.ShiftedHotCuePadsAreClear
            ? null
            : _padJobs.Translate(deck, page, pad, shifted, isDown);

    private ControllerEvent? TranslateMixerNote(NoteEvent msg)
    {
        if (msg.Key == _o.BrowsePressNote)
            return msg.IsDown ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased();
        if (!msg.IsDown) return null;
        if (msg.Key == _o.LoadDeck0Note) return new ControllerEvent.LoadToDeck(0);
        if (msg.Key == _o.LoadDeck1Note) return new ControllerEvent.LoadToDeck(1);
        if (msg.Key == _o.MasterCueNote) return new ControllerEvent.MasterCuePressed();
        return null;
    }

    /// <summary>BEAT ◀ ▶, one pair for both decks (on two channels where the unit has two effect units). The recognizer knows whether SHIFT is held, so both of a button's
    /// notes are the same event.</summary>
    private ControllerEvent? TranslateBeatArrow(NoteEvent msg)
    {
        if (!msg.IsDown) return null;
        if (msg.Key == _o.BeatLeftNote || msg.Key == _o.BeatLeftShiftNote) return new ControllerEvent.NudgeGrid(NoDeck, Beats: -1);
        if (msg.Key == _o.BeatRightNote || msg.Key == _o.BeatRightShiftNote) return new ControllerEvent.NudgeGrid(NoDeck, Beats: +1);
        return null;
    }

    // --- Input: knobs, faders and wheels --------------------------------------------

    public ControllerEvent? Translate(CcEvent msg)
    {
        if (msg.Channel == _o.Deck0Channel) return TranslateDeckControl(0, msg);
        if (msg.Channel == _o.Deck1Channel) return TranslateDeckControl(1, msg);
        if (msg.Channel == _o.MixerChannel) return TranslateMixerControl(msg);
        return null;
    }

    private ControllerEvent? TranslateDeckControl(int deck, CcEvent msg)
    {
        if (msg.Control == _o.ChannelVolumeControl) return new ControllerEvent.ChannelVolumeMoved(deck, msg.Value / MaxValue);
        if (msg.Control == _o.TempoControl) return new ControllerEvent.TempoMoved(deck, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.TrimControl) return new ControllerEvent.TrimMoved(deck, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqHighControl) return new ControllerEvent.EqMoved(deck, EqBand.High, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqMidControl) return new ControllerEvent.EqMoved(deck, EqBand.Mid, _centred.ToUnit(msg.Value));
        if (msg.Control == _o.EqLowControl) return new ControllerEvent.EqMoved(deck, EqBand.Low, _centred.ToUnit(msg.Value));

        if (msg.Control == _o.JogTopPlatterControl || msg.Control == _o.JogTopPlatterShiftControl)
            return Turn(deck, msg.Value, JogSource.TopPlatter);
        if (msg.Control == _o.JogSideRingControl || msg.Control == _o.JogSideRingShiftControl
            || msg.Control == _o.JogTopPlatterVinylOffControl)
            return Turn(deck, msg.Value, JogSource.SideRing);
        return null;
    }

    private ControllerEvent? Turn(int deck, int value, JogSource source)
    {
        int delta = value - _o.JogCenter;
        return delta == 0 ? null : new ControllerEvent.JogRotated(deck, delta, source);
    }

    private ControllerEvent? TranslateMixerControl(CcEvent msg)
    {
        if (msg.Control == _o.CrossfaderControl) return new ControllerEvent.CrossfaderMoved(msg.Value / MaxValue);
        if (msg.Control == _o.HeadphoneMixControl) return new ControllerEvent.HeadphoneMixMoved(msg.Value / MaxValue);
        if (msg.Control == _o.FilterDeck0Control) return new ControllerEvent.FilterMoved(0, msg.Value / MaxValue);
        if (msg.Control == _o.FilterDeck1Control) return new ControllerEvent.FilterMoved(1, msg.Value / MaxValue);
        if (msg.Control == _o.BrowseRotateControl)
        {
            // A signed 7-bit step: 1 and up clockwise, 127 and down counter-clockwise.
            int delta = msg.Value < 64 ? msg.Value : msg.Value - 128;
            return delta == 0 ? null : new ControllerEvent.BrowseRotated(delta);
        }
        return null;
    }

    // --- Output: lights ----------------------------------------------------------------

    public byte[]? RenderLight(ControllerLight light, bool on)
    {
        if (light.Function == LightFunction.MasterCue)
            return _o.MasterCueHasLight ? Light(_o.MixerChannel, _o.MasterCueNote, Velocity(on)) : null;
        if (light.Deck is not (0 or 1)) return null;
        if (light.Function == LightFunction.TrackLoaded)
            return _o.TrackLoadedLightStatus < 0 ? null : [(byte)_o.TrackLoadedLightStatus, (byte)light.Deck, Velocity(on)];

        int note = light.Function switch
        {
            LightFunction.Play => _o.PlayNote,
            LightFunction.TransportCue => _o.TransportCueNote,
            LightFunction.Cue when _o.HeadphoneCueHasLight => _o.HeadphoneCueNote,
            LightFunction.BeatSync => _o.BeatSyncNote,
            LightFunction.LoopIn => _o.LoopInNote,
            LightFunction.LoopOut => _o.LoopOutNote,
            LightFunction.PadMode when _o.PadModeButtonsHaveLights => PadModeNote((PadPage)light.Index),
            _ => PioneerDdjOptions.None,
        };
        return Light(DeckChannel(light.Deck), note, Velocity(on));
    }

    /// <summary>The pad's own light, and that of the button with the same job, where the unit has one: Key lock and
    /// the stems.</summary>
    public byte[]? RenderPadLight(int deck, PadPage page, int pad, PadLight light)
    {
        if (deck is not (0 or 1) || (uint)pad >= PadsPerPage || (uint)page >= PadPageCount) return null;
        bool on = light == PadLight.On;
        int noteBase = PadNoteBase(page);
        byte[]? padLight = noteBase < 0
            ? null
            : Light(deck == 0 ? _o.PadDeck0Channel : _o.PadDeck1Channel, noteBase + pad, on ? _o.PadLightOnVelocity : _o.LightOffVelocity);
        byte[]? buttonLight = Light(DeckChannel(deck), ButtonLike(page, pad), Velocity(on));
        if (buttonLight is null) return padLight;
        return padLight is null ? buttonLight : [.. padLight, .. buttonLight];
    }

    /// <summary>The note of the deck button that does what a pad does, or <see cref="PioneerDdjOptions.None"/>.</summary>
    private int ButtonLike(PadPage page, int pad)
    {
        if (page == PadPage.KeyShift && pad == KeyLockPad) return _o.KeyLockNote;
        if (page != PadPage.Sampler) return PioneerDdjOptions.None;
        if (pad == _o.PadJobs.StemDrumsPad) return _o.StemDrumsNote;
        if (pad == _o.PadJobs.StemVocalsPad) return _o.StemVocalsNote;
        return pad == _o.PadJobs.StemInstrumentalPad ? _o.StemInstrumentalNote : PioneerDdjOptions.None;
    }

    private int DeckChannel(int deck) => deck == 0 ? _o.Deck0Channel : _o.Deck1Channel;

    private byte[]? Light(int channel, int note, byte velocity) =>
        note < 0 ? null : [(byte)(_o.NoteOnStatusBase + channel - 1), (byte)note, velocity];

    private byte Velocity(bool on) => on ? _o.LightOnVelocity : _o.LightOffVelocity;

    /// <summary>The note of the button (alone or with SHIFT) that selects a page, or a negative number for no such button.</summary>
    private int PadModeNote(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadModeHotCueNote,
        PadPage.PadFx1 => _o.PadModePadFx1Note,
        PadPage.BeatJump => _o.PadModeBeatJumpNote,
        PadPage.Sampler => _o.PadModeSamplerNote,
        PadPage.Keyboard => _o.PadModeKeyboardNote,
        PadPage.PadFx2 => _o.PadModePadFx2Note,
        PadPage.BeatLoop => _o.PadModeBeatLoopNote,
        PadPage.KeyShift => _o.PadModeKeyShiftNote,
        _ => PioneerDdjOptions.None,
    };

    /// <summary>The note of a page's first pad, or a negative number for no such page.</summary>
    private int PadNoteBase(PadPage page) => page switch
    {
        PadPage.HotCue => _o.PadHotCueNoteBase,
        PadPage.PadFx1 => _o.PadFx1NoteBase,
        PadPage.BeatJump => _o.PadBeatJumpNoteBase,
        PadPage.Sampler => _o.PadSamplerNoteBase,
        PadPage.Keyboard => _o.PadKeyboardNoteBase,
        PadPage.PadFx2 => _o.PadFx2NoteBase,
        PadPage.BeatLoop => _o.PadBeatLoopNoteBase,
        _ => _o.PadKeyShiftNoteBase,
    };
}
