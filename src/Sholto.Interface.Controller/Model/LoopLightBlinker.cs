using Sholto.Data.Loops;
using Sholto.Data.Timing;

namespace Sholto.Interface.Controller.Model;

/// <summary>Drives the deck's loop IN and OUT LEDs and the playing-deck indicator: while a deck is playing
/// (and no loop is showing), IN, then OUT, then BEAT SYNC light in turn. A loop always wins the IN and OUT
/// LEDs, and BEAT SYNC stays lit while a loop is showing on a playing deck.</summary>
public sealed class LoopLightBlinker(IControlSurface surface, IFrameClock clock) : ILoopLightBlinker, IFrameTickHandler
{
    private const int Decks = 2;
    /// <summary>Half of a loop LED's blink period, and each step of the playing-deck indicator: the
    /// end-of-track PLAY flash's rhythm (400 ms lit, 400 ms dark), on the same frame clock.</summary>
    private const double BlinkHalfPeriodMs = 400;
    /// <summary>Interface order on the frame clock (the App core is 0..99).</summary>
    private const int FrameOrder = 100;
    private const int SequenceSteps = 3;

    private readonly IControlSurface _surface = surface;
    private readonly IFrameClock _clock = clock;
    private readonly bool[] _loop = new bool[Decks];
    private readonly bool[] _loopInPending = new bool[Decks];
    private readonly LoopEdge[] _adjusting = new LoopEdge[Decks];
    // What the lights show now, and when the current blink began (its phase counts from there, lit first).
    private readonly bool[] _loopInLit = new bool[Decks];
    private readonly bool[] _loopOutLit = new bool[Decks];
    private readonly bool[] _beatSyncLit = new bool[Decks];
    private readonly bool[] _blinking = new bool[Decks];
    private readonly DateTime[] _blinkSince = new DateTime[Decks];
    // Whether the deck is playing (shows the playing-deck indicator), and when it started.
    private readonly bool[] _playing = new bool[Decks];
    private readonly DateTime[] _playSince = new DateTime[Decks];
    private bool _started;

    public void Start()
    {
        if (_started) return;
        _started = true;
        _clock.Subscribe(this, FrameOrder);
    }

    public void Stop()
    {
        if (!_started) return;
        _started = false;
        _clock.Unsubscribe(this);
    }

    public void SetLoop(int deck, bool active)
    {
        _loop[deck] = active;
        PaintLights(deck, restartBlink: false, onlyIfChanged: false);
    }

    public void SetEdit(int deck, bool loopInPending, LoopEdge adjusting)
    {
        _loopInPending[deck] = loopInPending;
        _adjusting[deck] = adjusting;
        // A new pending IN (or an IN moved) and a new adjust edge start their blink lit, so the press shows.
        PaintLights(deck, restartBlink: true, onlyIfChanged: false);
    }

    public void SetPlaying(int deck, bool playing)
    {
        if (playing == _playing[deck]) return;
        _playing[deck] = playing;
        if (playing) _playSince[deck] = _clock.Now;
        PaintLights(deck, restartBlink: false, onlyIfChanged: false);
    }

    public void Reapply(int deck)
    {
        _surface.SetLoopLights(deck, _loopInLit[deck], _loopOutLit[deck]);
        _surface.SetBeatSyncLight(deck, _beatSyncLit[deck]);
    }

    /// <summary>Advance the loop blink and the playing-deck indicator. Writes only when a light changes.</summary>
    public void OnFrame(DateTime now)
    {
        if (!_started) return;
        for (var deck = 0; deck < Decks; deck++)
            if (_blinking[deck] || _playing[deck]) PaintLights(deck, restartBlink: false, onlyIfChanged: true);
    }

    /// <summary>The loop LEDs, or the playing-deck indicator when no loop is showing. A loop wins: a running loop
    /// lights IN and OUT, except the edge being adjusted with the jog blinks; with no loop a pending loop-in
    /// blinks IN and OUT stays dark. With no loop showing, a playing deck lights IN, then OUT, then BEAT SYNC
    /// in turn (each 400 ms); otherwise the lights are dark. BEAT SYNC stays lit while a loop shows on a playing
    /// deck.</summary>
    private void PaintLights(int deck, bool restartBlink, bool onlyIfChanged)
    {
        var adjusting = _loop[deck] ? _adjusting[deck] : LoopEdge.None;
        var inBlinks = _loop[deck] ? adjusting == LoopEdge.In : _loopInPending[deck];
        var outBlinks = adjusting == LoopEdge.Out;
        var blinking = inBlinks || outBlinks;
        if (blinking && (restartBlink || !_blinking[deck])) _blinkSince[deck] = _clock.Now;
        _blinking[deck] = blinking;
        var phase = blinking && BlinkOn(deck);
        var loopShows = _loop[deck] || _loopInPending[deck] || adjusting != LoopEdge.None;
        bool inLit, outLit, beatSyncLit;
        if (loopShows)
        {
            inLit = inBlinks ? phase : _loop[deck];
            outLit = outBlinks ? phase : _loop[deck];
            beatSyncLit = _playing[deck];
        }
        else if (_playing[deck])
        {
            var step = SequenceStep(deck);
            inLit = step == 0;
            outLit = step == 1;
            beatSyncLit = step == 2;
        }
        else
        {
            inLit = false;
            outLit = false;
            beatSyncLit = false;
        }
        if (onlyIfChanged && inLit == _loopInLit[deck] && outLit == _loopOutLit[deck] && beatSyncLit == _beatSyncLit[deck]) return;
        if (inLit != _loopInLit[deck] || outLit != _loopOutLit[deck])
        {
            _loopInLit[deck] = inLit;
            _loopOutLit[deck] = outLit;
            _surface.SetLoopLights(deck, inLit, outLit);
        }
        if (beatSyncLit != _beatSyncLit[deck])
        {
            _beatSyncLit[deck] = beatSyncLit;
            _surface.SetBeatSyncLight(deck, beatSyncLit);
        }
    }

    private bool BlinkOn(int deck)
    {
        var elapsedMs = Math.Max(0, (_clock.Now - _blinkSince[deck]).TotalMilliseconds);
        return ((long)(elapsedMs / BlinkHalfPeriodMs) & 1L) == 0;
    }

    private int SequenceStep(int deck)
    {
        var elapsedMs = Math.Max(0, (_clock.Now - _playSince[deck]).TotalMilliseconds);
        return (int)((long)(elapsedMs / BlinkHalfPeriodMs) % SequenceSteps);
    }
}