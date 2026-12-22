using Sholto.Data.Loops;
using Sholto.Data.Timing;

namespace Sholto.Interface.Controller.Model;

public sealed class LoopLightBlinker(IControlSurface surface, IFrameClock clock) : ILoopLightBlinker, IFrameTickHandler
{
    private const int Decks = 2;
    /// <summary>Half of a loop LED's blink period: the end-of-track PLAY flash's rhythm (400 ms lit, 400 ms dark),
    /// timed on the same frame clock.</summary>
    private const double BlinkHalfPeriodMs = 400;
    /// <summary>Interface order on the frame clock (the App core is 0..99).</summary>
    private const int FrameOrder = 100;

    private readonly IControlSurface _surface = surface;
    private readonly IFrameClock _clock = clock;
    private readonly bool[] _loop = new bool[Decks];
    private readonly bool[] _loopInPending = new bool[Decks];
    private readonly LoopEdge[] _adjusting = new LoopEdge[Decks];
    // What the loop LEDs show now, and when the current blink began (its phase counts from there, lit first).
    private readonly bool[] _loopInLit = new bool[Decks];
    private readonly bool[] _loopOutLit = new bool[Decks];
    private readonly bool[] _blinking = new bool[Decks];
    private readonly DateTime[] _blinkSince = new DateTime[Decks];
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
        PaintLoopLights(deck, restartBlink: false, onlyIfChanged: false);
    }

    public void SetEdit(int deck, bool loopInPending, LoopEdge adjusting)
    {
        _loopInPending[deck] = loopInPending;
        _adjusting[deck] = adjusting;
        // A new pending IN (or an IN moved) and a new adjust edge start their blink lit, so the press shows.
        PaintLoopLights(deck, restartBlink: true, onlyIfChanged: false);
    }

    public void Reapply(int deck) => _surface.SetLoopLights(deck, _loopInLit[deck], _loopOutLit[deck]);

    /// <summary>Advance the loop LEDs' blink. Writes only when a blinking LED changes phase.</summary>
    public void OnFrame(DateTime now)
    {
        if (!_started) return;
        for (var deck = 0; deck < Decks; deck++)
            if (_blinking[deck]) PaintLoopLights(deck, restartBlink: false, onlyIfChanged: true);
    }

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
}
