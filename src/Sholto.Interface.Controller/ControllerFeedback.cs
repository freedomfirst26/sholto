using Sholto.Data;
using Sholto.Data.BeatFx;
using Sholto.Data.Transitions;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller;

/// <summary>Maps App state events to the controller's LEDs, and keeps the last value of each so the
/// lights can be repainted. Which LED shows what lives here: play state is the PLAY LED (solid
/// while playing, blinking with the end-of-track flash), IN and OUT are lit while a loop is engaged (IN blinks
/// alone while a loop-in is pending, and the edge being adjusted with the jog blinks while the other stays lit), PLAY
/// on the deck queued for a phrase transition blinks with the transition's blink phase until the line (then returns
/// to the deck's play state), the track-loaded light follows the deck holding a track, each channel meter follows the deck's post-fader level, the cue buttons light with headphone/master
/// cue, the transport CUE button's light follows the App (lit at the cue point, blinking away from it), the BEAT FX
/// section's FX ON/OFF light follows the Beat FX unit (lit while it is on), and the pad page lights its page light and puts the hardware into the same pad mode. Pad
/// lights are on/off only (the cue colours are shown on screen). Each page's pads: HOT CUE lights each
/// pad with a saved cue; PAD FX1 pad 1 is the echo (lit while on), pads 2-7 are always lit and pad 8 stays dark;
/// BEAT JUMP and BEAT LOOP pads are all lit; SAMPLER pads 1-3 are lit while their stem is audible and
/// pads 5-7 while it is the only audible one; KEY SHIFT pad 1 is lit while the deck's Key lock is on and
/// pads 2-8 stay dark; KEYBOARD and PAD FX2 pads have no job and stay dark.</summary>
public sealed class ControllerFeedback(IControlSurface surface, IEventSubscriber subscriber, IFrameClock clock)
    : IControllerFeedback, IFrameTickHandler, IEventHandler<DeckLoopEditChanged>,
      IEventHandler<DeckPlayStateChanged>, IEventHandler<StemMuteChanged>, IEventHandler<EchoChanged>,
      IEventHandler<HeadphoneCueChanged>, IEventHandler<MasterCueChanged>, IEventHandler<PadPageChanged>,
      IEventHandler<InspectModeChanged>, IEventHandler<DeckHotCuesChanged>,
      IEventHandler<DeckCueLightChanged>, IEventHandler<DeckLoopChanged>, IEventHandler<DeckContentChanged>,
      IEventHandler<DeckLevelChanged>, IEventHandler<TransitionChanged>, IEventHandler<DeckKeyLockChanged>,
      IEventHandler<BeatFxChanged>
{
    private const int Decks = 2;
    private const int PadsPerPage = 8;
    private const int Stems = StemMuteChanged.StemsPerDeck;
    // The pads of the PAD FX1 and SAMPLER pages that are lit by something (0-based).
    private const int EchoPad = 0;
    private const int CrushPad = 1;
    private const int RollPad = 2;
    private const int TransPad = 3;
    private const int ReverbPad = 4;
    private const int FlangerPad = 5;
    private const int FilterPad = 6;
    private const int DarkPad = 7;       // PAD FX1 pad 8 does nothing
    private const int SoloPadBase = 4;   // pads 5-7 solo vocals / instrumental / drums
    private const int KeyLockPad = 0;    // KEY SHIFT pad 1
    /// <summary>Half of a loop LED's blink period: the end-of-track PLAY flash's rhythm (400 ms lit, 400 ms dark),
    /// timed on the same frame clock.</summary>
    private const double BlinkHalfPeriodMs = 400;
    /// <summary>Interface order on the frame clock (the App core is 0..99).</summary>
    private const int FrameOrder = 100;
    // Stem index (0 drums, 1 vocals, 2 instrumental) -> its pad offset: pad 1 is vocals, 2 instrumental, 3 drums.
    private int PadOfStem(int stem) => (stem + 2) % Stems;

    private readonly IControlSurface _surface = surface;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IFrameClock _clock = clock;
    private readonly bool[] _play = new bool[Decks];
    private readonly bool[] _loop = new bool[Decks];
    private readonly bool[] _loopInPending = new bool[Decks];
    private readonly LoopEdge[] _adjusting = new LoopEdge[Decks];
    // What the loop LEDs show now, and when the current blink began (its phase counts from there, lit first).
    private readonly bool[] _loopInLit = new bool[Decks];
    private readonly bool[] _loopOutLit = new bool[Decks];
    private readonly bool[] _blinking = new bool[Decks];
    private readonly DateTime[] _blinkSince = new DateTime[Decks];
    private bool _clockSubscribed;
    private readonly bool[] _loaded = new bool[Decks];
    private readonly bool[,] _stemLit = new bool[Decks, StemMuteChanged.StemsPerDeck];
    private readonly bool[] _echo = new bool[Decks];
    private readonly bool[] _keyLock = new bool[Decks];
    private readonly PadLight[,] _hotCueLight = new PadLight[Decks, PadsPerPage];
    private readonly bool[] _headphoneCue = new bool[Decks];
    private readonly bool[] _transportCue = new bool[Decks];
    private readonly PadPage[] _padPage = [PadPage.HotCue, PadPage.HotCue];
    private bool _masterCue;
    private bool _beatFxOn;
    // The deck whose PLAY blinks because it is queued for a phrase transition (-1 = none), and the blink phase.
    private int _queuedDeck = -1;
    private bool _queueFlashOn;
    private bool _inspecting;
    private readonly List<IDisposable> _subscriptions = [];

    public void Subscribe()
    {
        Unsubscribe();
        _subscriptions.Add(_subscriber.Subscribe<DeckPlayStateChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<StemMuteChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<EchoChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<HeadphoneCueChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<MasterCueChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<PadPageChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<InspectModeChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckHotCuesChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckCueLightChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLoopChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLoopEditChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckContentChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLevelChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<TransitionChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckKeyLockChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<BeatFxChanged>(this));
        // Nothing publishes the pads that are always lit, so paint them here (and again on a reconnect,
        // which resubscribes).
        for (var deck = 0; deck < Decks; deck++)
        {
            PaintStaticPads(deck);
            PaintKeyLockPad(deck);
        }
        // The clock has no unsubscribe, so join it once; a reconnect's resubscribe keeps the same tick.
        if (!_clockSubscribed)
        {
            _clockSubscribed = true;
            _clock.Subscribe(this, FrameOrder);
        }
    }

    public void Resubscribe() => Subscribe();

    public void Reapply()
    {
        for (var deck = 0; deck < Decks; deck++)
        {
            _surface.SetPlayLight(deck, PlayLight(deck));
            _surface.SetBeatSyncLight(deck, _play[deck]);
            _surface.SetLoopLights(deck, _loopInLit[deck], _loopOutLit[deck]);
            _surface.SetTrackLoadedLight(deck, _loaded[deck]);
            PaintHotCuePads(deck);
            PaintEchoPad(deck);
            PaintSamplerPads(deck);
            PaintStaticPads(deck);
            PaintKeyLockPad(deck);
            _surface.SetHeadphoneCueLight(deck, _headphoneCue[deck]);
            _surface.SetTransportCueLight(deck, _transportCue[deck]);
            _surface.SetPadPage(deck, _padPage[deck]);
        }
        _surface.SetMasterCueLight(_masterCue);
        _surface.SetBeatFxLight(_beatFxOn);
    }

    /// <summary>The App's Inspect mode ended: no state changed while it was on (the controller's commands
    /// were only echoed), but the DJ may have pressed a pad-mode button away from the App's page, so
    /// repaint every light from the cache. Turning Inspect on needs nothing.</summary>
    public void Handle(in InspectModeChanged e)
    {
        var wasInspecting = _inspecting;
        _inspecting = e.On;
        if (wasInspecting && !e.On) Reapply();
    }

    public void Handle(in DeckPlayStateChanged e)
    {
        if (!InRange(e.Deck)) return;
        _play[e.Deck] = e.Phase switch
        {
            PlayPhase.Playing => true,
            PlayPhase.Ending => e.EndFlashOn,
            _ => false,
        };
        _surface.SetPlayLight(e.Deck, PlayLight(e.Deck));
        _surface.SetBeatSyncLight(e.Deck, _play[e.Deck]);
    }

    /// <summary>While a deck is queued (Armed, or PreRoll before the line) its PLAY blinks with
    /// <see cref="TransitionChanged.FlashOn"/>; any other stage hands PLAY back to the deck's play state.</summary>
    public void Handle(in TransitionChanged e)
    {
        var queued = (e.Stage is TransitionStage.Armed or TransitionStage.PreRoll) && InRange(e.ToDeck) ? e.ToDeck : -1;
        var previous = _queuedDeck;
        _queuedDeck = queued;
        _queueFlashOn = e.FlashOn;
        if (previous >= 0 && previous != queued) _surface.SetPlayLight(previous, _play[previous]);
        if (queued >= 0) _surface.SetPlayLight(queued, _queueFlashOn);
    }

    public void Handle(in DeckLoopChanged e)
    {
        if (!InRange(e.Deck)) return;
        _loop[e.Deck] = e.Active;
        PaintLoopLights(e.Deck, restartBlink: false, onlyIfChanged: false);
    }

    public void Handle(in DeckLoopEditChanged e)
    {
        if (!InRange(e.Deck)) return;
        _loopInPending[e.Deck] = e.PendingInSec is not null;
        _adjusting[e.Deck] = e.Adjusting;
        // A new pending IN (or an IN moved) and a new adjust edge start their blink lit, so the press shows.
        PaintLoopLights(e.Deck, restartBlink: true, onlyIfChanged: false);
    }

    /// <summary>Advance the loop LEDs' blink. Writes only when a blinking LED changes phase.</summary>
    public void OnFrame(DateTime now)
    {
        if (_subscriptions.Count == 0) return;   // disposed: the clock cannot be left, so stop writing instead
        for (var deck = 0; deck < Decks; deck++)
            if (_blinking[deck]) PaintLoopLights(deck, restartBlink: false, onlyIfChanged: true);
    }

    public void Handle(in DeckContentChanged e)
    {
        if (!InRange(e.Deck)) return;
        _loaded[e.Deck] = e.IsLoaded;
        _surface.SetTrackLoadedLight(e.Deck, e.IsLoaded);
    }

    /// <summary>The meter is not cached: it is a stream, and the surface sends only a changed value.</summary>
    public void Handle(in DeckLevelChanged e)
    {
        if (InRange(e.Deck)) _surface.SetLevelMeter(e.Deck, e.Level);
    }

    public void Handle(in StemMuteChanged e)
    {
        if (!InRange(e.Deck) || e.Stem < 0 || e.Stem >= StemMuteChanged.StemsPerDeck) return;
        _stemLit[e.Deck, e.Stem] = !e.Muted;
        PaintSamplerPads(e.Deck);
    }

    public void Handle(in EchoChanged e)
    {
        if (!InRange(e.Deck)) return;
        _echo[e.Deck] = e.On;
        PaintEchoPad(e.Deck);
    }

    public void Handle(in DeckKeyLockChanged e)
    {
        if (!InRange(e.Deck)) return;
        _keyLock[e.Deck] = e.On;
        PaintKeyLockPad(e.Deck);
    }

    public void Handle(in DeckHotCuesChanged e)
    {
        if (!InRange(e.Deck)) return;
        for (var pad = 0; pad < PadsPerPage; pad++) _hotCueLight[e.Deck, pad] = PadLight.Off;
        foreach (var cue in e.Cues)
            if ((uint)cue.Pad < PadsPerPage) _hotCueLight[e.Deck, cue.Pad] = PadLight.On;
        PaintHotCuePads(e.Deck);
    }

    public void Handle(in DeckCueLightChanged e)
    {
        if (!InRange(e.Deck)) return;
        _transportCue[e.Deck] = e.On;
        _surface.SetTransportCueLight(e.Deck, e.On);
    }

    public void Handle(in HeadphoneCueChanged e)
    {
        if (!InRange(e.Deck)) return;
        _headphoneCue[e.Deck] = e.On;
        _surface.SetHeadphoneCueLight(e.Deck, e.On);
    }

    public void Handle(in MasterCueChanged e)
    {
        _masterCue = e.On;
        _surface.SetMasterCueLight(e.On);
    }

    public void Handle(in BeatFxChanged e)
    {
        _beatFxOn = e.On;
        _surface.SetBeatFxLight(e.On);
    }

    public void Handle(in PadPageChanged e)
    {
        if (!InRange(e.Deck)) return;
        _padPage[e.Deck] = e.Page;
        _surface.SetPadPage(e.Deck, e.Page);
    }

    public void Dispose() => Unsubscribe();

    /// <summary>The loop LEDs: a running loop lights IN and OUT, except that the edge being adjusted with the jog
    /// blinks; with no loop, a pending loop-in blinks IN and OUT stays dark; otherwise both are dark.</summary>
    private void PaintLoopLights(int deck, bool restartBlink, bool onlyIfChanged)
    {
        var adjusting = _loop[deck] ? _adjusting[deck] : LoopEdge.None;
        var inBlinks = _loop[deck] ? adjusting == LoopEdge.In : _loopInPending[deck];
        var outBlinks = adjusting == LoopEdge.Out;
        var blinking = inBlinks || outBlinks;
        if (blinking && (restartBlink || !_blinking[deck])) _blinkSince[deck] = _clock.Now;
        _blinking[deck] = blinking;
        var phase = blinking && BlinkOn(deck);
        var inLit = inBlinks ? phase : _loop[deck];
        var outLit = outBlinks ? phase : _loop[deck];
        if (onlyIfChanged && inLit == _loopInLit[deck] && outLit == _loopOutLit[deck]) return;
        _loopInLit[deck] = inLit;
        _loopOutLit[deck] = outLit;
        _surface.SetLoopLights(deck, inLit, outLit);
    }

    private bool BlinkOn(int deck)
    {
        var elapsedMs = Math.Max(0, (_clock.Now - _blinkSince[deck]).TotalMilliseconds);
        return ((long)(elapsedMs / BlinkHalfPeriodMs) & 1L) == 0;
    }

    private void PaintHotCuePads(int deck)
    {
        for (var pad = 0; pad < PadsPerPage; pad++)
            _surface.SetPadLight(deck, PadPage.HotCue, pad, _hotCueLight[deck, pad]);
    }

    private void PaintEchoPad(int deck) =>
        _surface.SetPadLight(deck, PadPage.PadFx1, EchoPad, _echo[deck] ? PadLight.On : PadLight.Off);

    private void PaintKeyLockPad(int deck) =>
        _surface.SetPadLight(deck, PadPage.KeyShift, KeyLockPad, _keyLock[deck] ? PadLight.On : PadLight.Off);

    /// <summary>Pads 1-3 are lit while their stem is audible, pads 5-7 while it is the only audible one,
    /// pads 4 and 8 stay dark.</summary>
    private void PaintSamplerPads(int deck)
    {
        for (var stem = 0; stem < Stems; stem++)
        {
            _surface.SetPadLight(deck, PadPage.Sampler, PadOfStem(stem), _stemLit[deck, stem] ? PadLight.On : PadLight.Off);
            _surface.SetPadLight(deck, PadPage.Sampler, SoloPadBase + PadOfStem(stem), OnlyAudible(deck, stem) ? PadLight.On : PadLight.Off);
        }
    }

    private bool OnlyAudible(int deck, int stem)
    {
        for (var other = 0; other < Stems; other++)
            if (_stemLit[deck, other] != (other == stem)) return false;
        return true;
    }

    /// <summary>The pads no event drives: the roll, crush, trans, reverb, flanger and filter pads are always lit, and so is every BEAT JUMP and BEAT LOOP
    /// pad; every pad of the pages with no job (KEYBOARD, PAD FX2) is dark, and so are KEY SHIFT pads 2-8
    /// (pad 1 follows Key lock, see <see cref="PaintKeyLockPad"/>).</summary>
    private void PaintStaticPads(int deck)
    {
        _surface.SetPadLight(deck, PadPage.PadFx1, RollPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, CrushPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, TransPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, ReverbPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, FlangerPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, FilterPad, PadLight.On);
        _surface.SetPadLight(deck, PadPage.PadFx1, DarkPad, PadLight.Off);
        for (var pad = 0; pad < PadsPerPage; pad++)
        {
            _surface.SetPadLight(deck, PadPage.BeatJump, pad, PadLight.On);
            _surface.SetPadLight(deck, PadPage.BeatLoop, pad, PadLight.On);
            _surface.SetPadLight(deck, PadPage.Keyboard, pad, PadLight.Off);
            _surface.SetPadLight(deck, PadPage.PadFx2, pad, PadLight.Off);
            if (pad != KeyLockPad) _surface.SetPadLight(deck, PadPage.KeyShift, pad, PadLight.Off);
        }
    }

    private void Unsubscribe()
    {
        foreach (var s in _subscriptions) s.Dispose();
        _subscriptions.Clear();
    }

    /// <summary>PLAY's light: the queue blink on the queued deck, else the deck's play state.</summary>
    private bool PlayLight(int deck) => deck == _queuedDeck ? _queueFlashOn : _play[deck];

    private bool InRange(int deck) => deck is >= 0 and < Decks;
}
