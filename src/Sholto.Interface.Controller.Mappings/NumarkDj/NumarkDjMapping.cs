using Sholto.Data.Cues;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Mappings.NumarkDj;

/// <summary>
/// The mapping of the Numark units, <b>never tried on a real one</b>. Each device is a set of numbers: a class derived from
/// <see cref="NumarkDjOptions"/>. On a four-deck unit only decks 1 and 2 are mapped; decks 3 and 4 have channels of their
/// own, which match nothing here.
/// <para><b>The pads are hot cues in every pad mode.</b> They send the same notes whichever mode is lit, because on these units
/// the program keeps the mode, not the controller. The pad-mode buttons therefore do nothing.</para>
/// <para>Also left out: PITCH BEND, SCRATCH, the FX section, TAP, SHIFT + SYNC and the MASTER and headphone gain knobs, for
/// which Sholto has no job; the second crossfader message (deck 2's channel), whose purpose is unclear; and the level
/// meters and wheel displays, whose scale or format is.</para>
/// </summary>
public sealed class NumarkDjMapping : IControllerMapping
{
    private const double MaxValue = 127.0;

    private readonly NumarkDjOptions _o;
    private readonly PadJobs _padJobs;
    private readonly CentreDetentScale _centred = new();
    private readonly SignedStep _step = new();
    // The wheel sends one message for its top and its edge, so the touch sensor tells the two apart. MIDI thread only.
    private readonly bool[] _touched = new bool[2];

    public NumarkDjMapping(NumarkDjOptions options)
    {
        _o = options;
        _padJobs = new PadJobs(_o.PadJobs);
    }

    public string DeviceNameMatch => _o.DeviceNameMatch;

    public IReadOnlyList<string> AudioDeviceNameMatches => _o.AudioDeviceNameMatches;

    public bool IsExperimental => true;

    public byte[]? StartupInit() => _o.StartupMessage.Length == 0 ? null : _o.StartupMessage;

    // --- Input: notes ------------------------------------------------------------

    public ControllerEvent? Translate(NoteEvent msg)
    {
        if (msg.Channel == _o.Deck0Channel) return TranslateDeckNote(0, msg);
        if (msg.Channel == _o.Deck1Channel) return TranslateDeckNote(1, msg);
        if (msg.Channel == _o.PadDeck0Channel) return TranslatePadNote(0, msg);
        if (msg.Channel == _o.PadDeck1Channel) return TranslatePadNote(1, msg);
        return msg.Channel == _o.MixerChannel ? TranslateMixerNote(msg) : null;
    }

    private ControllerEvent? TranslateDeckNote(int deck, NoteEvent msg)
    {
        // Held controls: both edges matter.
        if (msg.Key == _o.DeckShiftNote) return new ControllerEvent.DeckShift(deck, msg.IsDown);
        if (msg.Key == _o.CueNote) return new ControllerEvent.TransportCuePressed(deck, Shifted: false, msg.IsDown);
        if (msg.Key == _o.JogTouchNote)
        {
            _touched[deck] = msg.IsDown;
            return new ControllerEvent.JogTouch(deck, msg.IsDown);
        }

        if (!msg.IsDown) return null;
        if (msg.Key == _o.PlayNote) return new ControllerEvent.PlayPressed(deck);
        if (msg.Key == _o.ShiftPlayNote) return new ControllerEvent.ShiftPlayPressed(deck);
        if (msg.Key == _o.ShiftCueNote) return new ControllerEvent.TransportCuePressed(deck, Shifted: true);
        if (msg.Key == _o.SyncNote) return new ControllerEvent.BeatSyncPressed(deck);
        if (msg.Key == _o.HeadphoneCueNote) return new ControllerEvent.CueToggle(deck);
        if (msg.Key == _o.KeyLockNote) return new ControllerEvent.KeyShiftPad(deck, 0, Pressed: true);
        if (msg.Key == _o.CycleTempoRangeNote) return new ControllerEvent.CycleTempoRange(deck);
        return null;
    }

    private ControllerEvent? TranslatePadNote(int deck, NoteEvent msg)
    {
        int pad = msg.Key - _o.PadNoteBase;
        if ((uint)pad < (uint)_o.PadsPerDeck) return _padJobs.Translate(deck, PadPage.HotCue, pad, shifted: false, msg.IsDown);
        if (_o.PadShiftNoteOffset > 0 && (uint)(pad - _o.PadShiftNoteOffset) < (uint)_o.PadsPerDeck)
            return _padJobs.Translate(deck, PadPage.HotCue, pad - _o.PadShiftNoteOffset, shifted: true, msg.IsDown);

        if (!msg.IsDown) return null;
        if (msg.Key == _o.LoopNote) return new ControllerEvent.BeatLoopToggle(deck, _o.LoopBars);
        if (msg.Key == _o.ReloopNote) return new ControllerEvent.Reloop(deck);
        if (msg.Key == _o.CallPreviousNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Previous);
        if (msg.Key == _o.CallNextNote) return new ControllerEvent.CueLoopCall(deck, CallDirection.Next);
        if (msg.Key == _o.LoopInNote) return new ControllerEvent.LoopIn(deck);
        if (msg.Key == _o.LoopOutNote) return new ControllerEvent.LoopOut(deck);
        return null;
    }

    private ControllerEvent? TranslateMixerNote(NoteEvent msg)
    {
        if (msg.Key == _o.BrowsePressNote)
            return msg.IsDown ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased();
        if (!msg.IsDown) return null;
        if (msg.Key == _o.LoadDeck0Note) return new ControllerEvent.LoadToDeck(0);
        return msg.Key == _o.LoadDeck1Note ? new ControllerEvent.LoadToDeck(1) : null;
    }

    // --- Input: knobs, faders and wheels --------------------------------------------

    public ControllerEvent? Translate(CcEvent msg)
    {
        if (msg.Channel == _o.Deck0Channel) return TranslateDeckControl(0, msg);
        if (msg.Channel == _o.Deck1Channel) return TranslateDeckControl(1, msg);
        if (msg.Channel == _o.HeadphoneMixChannel && msg.Control == _o.HeadphoneMixControl)
            return new ControllerEvent.HeadphoneMixMoved(msg.Value / MaxValue);
        if (msg.Channel != _o.MixerChannel) return null;
        if (msg.Control == _o.CrossfaderControl) return new ControllerEvent.CrossfaderMoved(msg.Value / MaxValue);
        if (msg.Control != _o.BrowseRotateControl) return null;
        int steps = _step.ToDelta(msg.Value);
        return steps == 0 ? null : new ControllerEvent.BrowseRotated(steps);
    }

    private ControllerEvent? TranslateDeckControl(int deck, CcEvent msg)
    {
        if (msg.Control == _o.JogControl)
        {
            int steps = _step.ToDelta(msg.Value);
            return steps == 0
                ? null
                : new ControllerEvent.JogRotated(deck, steps * _o.JogTicksPerStep, _touched[deck] ? JogSource.TopPlatter : JogSource.SideRing);
        }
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

    // --- Output: lights ----------------------------------------------------------------

    public byte[]? RenderLight(ControllerLight light, bool on)
    {
        if (light.Deck is not (0 or 1)) return null;
        int deckChannel = light.Deck == 0 ? _o.Deck0Channel : _o.Deck1Channel;
        return light.Function switch
        {
            LightFunction.Play => Light(deckChannel, _o.PlayNote, on),
            LightFunction.TransportCue => Light(deckChannel, _o.CueNote, on),
            LightFunction.BeatSync => Light(deckChannel, _o.SyncNote, on),
            LightFunction.Cue when _o.HeadphoneCueHasLight => Light(deckChannel, _o.HeadphoneCueNote, on),
            LightFunction.LoopIn => Light(PadChannel(light.Deck), _o.LoopNote, on),
            _ => null,
        };
    }

    public byte[]? RenderPadLight(int deck, PadPage page, int pad, PadLight light) =>
        deck is not (0 or 1) || page != PadPage.HotCue || (uint)pad >= (uint)_o.PadsPerDeck
            ? null
            : Light(PadChannel(deck), _o.PadNoteBase + pad, light == PadLight.On);

    private int PadChannel(int deck) => deck == 0 ? _o.PadDeck0Channel : _o.PadDeck1Channel;

    private byte[]? Light(int channel, int note, bool on) =>
        note < 0 ? null : [(byte)(_o.NoteOnStatusBase + channel - 1), (byte)note, on ? _o.LightOnVelocity : _o.LightOffVelocity];
}
