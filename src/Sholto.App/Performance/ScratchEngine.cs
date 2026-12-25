using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>Platter physics, one <see cref="ScratchState"/> per deck. Every platter-feel number lives in
/// <see cref="ScratchOptions"/>. Pause on a scratch-capable deck is a vinyl brake: the scratch coast rides
/// down to zero, THEN pauses; a second press mid-brake cancels and spins back to normal playback.
/// All methods run on the app thread; <see cref="Turn"/> and <see cref="Touch"/> allocate nothing.</summary>
public sealed class ScratchEngine : IScratchEngine
{
    private readonly IDecks _decks;
    private readonly IPlaybackRequests _requests;
    private readonly IJogRecencyWriter _recency;
    private readonly IFrameClock _clock;
    private readonly ScratchOptions _options;
    private readonly ILog _log;
    private readonly TimeSpan _velocityWindow;
    private readonly TimeSpan _velocityOverdueMin;
    private readonly ScratchState _state1 = new();
    private readonly ScratchState _state2 = new();

    public ScratchEngine(IDecks decks, IPlaybackRequests requests, IJogRecencyWriter recency,
                         IFrameClock clock, IOptions<ScratchOptions> options,
                         ILog log)
    {
        _decks = decks;
        _requests = requests;
        _recency = recency;
        _clock = clock;
        _options = options.Value;
        _velocityWindow = TimeSpan.FromSeconds(_options.VelocityWindowSec);
        _velocityOverdueMin = TimeSpan.FromSeconds(_options.VelocityOverdueMinSec);
        _log = log;
        _requests.BrakePauseRequested += OnBrakePauseRequested;
        _decks.Deck1.ScratchEnded += ForgetDeck1;
        _decks.Deck2.ScratchEnded += ForgetDeck2;
    }

    public ScratchState StateOf(int deck) => deck == 0 ? _state1 : _state2;

    public void Dispose()
    {
        _requests.BrakePauseRequested -= OnBrakePauseRequested;
        _decks.Deck1.ScratchEnded -= ForgetDeck1;
        _decks.Deck2.ScratchEnded -= ForgetDeck2;
    }

    private void ForgetDeck1() => Forget(_state1);

    private void ForgetDeck2() => Forget(_state2);

    /// <summary>The deck's scratch is over, ended here or by someone else (a track landed, a hot cue took the deck): the platter is
    /// idle. A hand still resting on it is remembered, and grabs again when it next moves or lands.</summary>
    private void Forget(ScratchState st)
    {
        st.Active = false;
        st.PauseAtEnd = false;
        st.Coasting = false;
        st.Following = false;
        st.SettleSec = 0;
        st.LastFlushAt = DateTime.MinValue;
        st.Ticks.Clear();
    }

    private void OnBrakePauseRequested(int deck)
    {
        var st = StateOf(deck);
        var session = _decks.DeckFor(deck);

        if (st.Active && st.PauseAtEnd && !st.Touching)
        {
            // Second press mid-brake: cancel — hand the provider back at normal
            // speed and keep playing (press-pause-press = "changed my mind").
            session.EndScratch(keepPlaying: true);
            return;
        }

        if (st.Active && !st.WasPlaying)
        {
            // A stopped record under the hand (or one PLAY had just told to stop): the motor is on again, and the
            // record plays when the hand lifts.
            st.PauseAtEnd = false;
            st.WasPlaying = true;
            session.IsBraking = false;
            session.IsStopping = false;
            return;
        }

        if (st.Active)
        {
            // Pause pressed MID-SCRATCH (backspin still coasting, or hand still
            // on the platter): don't kill the spin — let it finish its motion,
            // just park instead of resuming when it comes to rest. Velocity and
            // friction are left untouched; only the landing changes.
            st.PauseAtEnd = true;
            st.WasPlaying = false;   // coast target → 0 (rest), not forward speed
            session.IsStopping = true;
            return;
        }

        st.Active = true;
        st.Coasting = true;                 // already released — this is a brake
        st.PauseAtEnd = true;
        st.WasPlaying = false;              // coast target = 0 (spin down to a stop)
        st.Velocity = session.Tempo.PlaybackSpeed;
        st.TailTau = _options.CoastTailTauSec;
        st.LastTickAt = DateTime.MinValue;  // no "recent ticks" → straight to the coast branch
        session.IsScratching = true;         // suppress magnetism during the brake
        session.IsBraking = true;
        session.IsStopping = true;
    }

    public void Touch(int deck, bool touching, bool shifted)
    {
        var session = _decks.DeckFor(deck);
        var st = StateOf(deck);
        st.Touching = touching;
        // Hand leaves with a deck still scratching: follow the platter's own motion until it settles.
        // Hand lands: stop following, the finger owns the platter again.
        st.Following = !touching && st.Active && !st.PauseAtEnd && _options.FollowPlatterAfterRelease;
        st.SettleSec = 0;
        // Hand lands: grab now, at rate = the deck's current speed, so
        // the sound holds under the finger (rate → 0 as no ticks
        // arrive) rather than waiting for the first tick. Shift + touch
        // is the silent fast-search, not a grab; a brake in flight
        // keeps its own state.
        if (touching && !st.Active && !shifted && session.Scratch.CanScratch)
        {
            st.Active = true;
            st.PauseAtEnd = false;
            st.WasPlaying = session.Loading.IsPlaying;
            st.Velocity = st.WasPlaying ? session.Tempo.PlaybackSpeed : 0;
            st.Ticks.Clear();
            session.IsScratching = true;
            if (_options.Log)
                _log.Info($"TOUCH deck={deck} playing={st.WasPlaying} pos={session.Playhead.PlayPosition:F3}");
        }
        else if (!touching && _options.Log)
            _log.Info($"LIFT  deck={deck} v={st.Velocity:F2}");
    }

    public void Turn(int deck, int delta)
    {
        var session = _decks.DeckFor(deck);
        var st = StateOf(deck);
        if (!st.Active)
        {
            st.Active = true;
            st.PauseAtEnd = false;
            st.WasPlaying = session.Loading.IsPlaying;
            // Start from the deck's actual current rate, not 0 — a
            // grab on a playing deck shouldn't hiccup to silence
            // before the hand's motion takes over.
            st.Velocity = st.WasPlaying ? session.Tempo.PlaybackSpeed : 0;
            st.Ticks.Clear();
            session.IsScratching = true;
            if (_options.Log)
                _log.Info($"GRAB deck={deck} playing={st.WasPlaying} pos={session.Playhead.PlayPosition:F3}");
        }
        var now = _clock.Now;
        st.TickAccum += delta * _options.ScratchSecsPerTick;
        st.Ticks.Add(now, delta);
        st.LastTickAt = now;
    }

    /// <summary>Per-deck: turn accumulated top-platter ticks into a smoothed
    /// signed varispeed rate and push it into the deck (ScratchRate), or —
    /// once ticks stop arriving — decay that rate back to the deck's resting
    /// rate and hand the provider back (EndScratch). No-op while the platter
    /// hasn't been touched (<see cref="ScratchState.Active"/> false).</summary>
    public void Tick(int deck, DateTime now)
    {
        var st = StateOf(deck);
        if (!st.Active) return;
        var session = _decks.DeckFor(deck);

        double dt = st.LastFlushAt == DateTime.MinValue ? 1.0 / 60.0 : (now - st.LastFlushAt).TotalSeconds;
        if (dt <= 0) dt = 1.0 / 60.0;
        st.LastFlushAt = now;

        // Hand on = the touch sensor says so, OR ticks are still arriving (a
        // flung platter keeps ticking after the hand has lifted — that free
        // spin is the real backspin, so it counts as "still driving"). The
        // tick-gap timeout is only a fallback now, not the release detector.
        bool tickedThisWindow = (now - st.LastTickAt).TotalMilliseconds < _options.ReleaseIdleMs;
        bool handOn = st.Touching || tickedThisWindow;

        if (handOn)
        {
            // Grabbed and moving: exponential low-pass of the raw velocity toward the smoothed value Deck actually plays
            // at. The raw velocity is measured from the jog messages' own timing (PlatterTickWindow); only before there
            // are two messages to time does it fall back to this frame's ticks ÷ elapsed time, which beats against the
            // message rate and warbles a steady wind.
            double? ticksPerSecond = st.Ticks.TicksPerSecond(now, _velocityWindow, _options.VelocityOverdueIntervals, _velocityOverdueMin);
            double rawVelocity = ticksPerSecond is { } tps ? tps * _options.ScratchSecsPerTick : st.TickAccum / dt;
            st.TickAccum = 0;
            double alpha = 1 - Math.Exp(-dt / _options.SmoothingTauSec);
            st.Velocity += (rawVelocity - st.Velocity) * alpha;
            st.Coasting = false;   // hand is back on — re-arm the release
            if (st.Following && !st.Touching)
            {
                // Released but the platter is still spinning: playback stays suspended and the audio follows the
                // platter's real speed until it stops or settles into forward play speed, then hands back.
                double fwd = st.WasPlaying ? session.Tempo.PlaybackSpeed : 0.0;
                bool inBand = st.WasPlaying && fwd > 0
                    && Math.Abs(st.Velocity - fwd) <= fwd * _options.FollowForwardBand;
                bool stopped = Math.Abs(st.Velocity) < _options.FollowStopSpeed;
                st.SettleSec = (inBand || stopped) ? st.SettleSec + dt : 0;
                if (st.SettleSec >= _options.FollowSettleSec)
                {
                    // Hand back at the current position, at the deck's own speed: no seek, no jump.
                    FinishCoast(deck, st, session);
                    return;
                }
            }
            session.Scratch.ScratchRate(st.Velocity);
            if (_options.Log)
                _log.Info($"MOVE v={st.Velocity,7:F2} pos={session.Playhead.PlayPosition,7:F3}");
        }
        else
        {
            // Let go. The deck resumes from exactly where the hand left it: no momentum is added, so the
            // platter's own motion (the controller keeps ticking while it free-spins) is the only spin there is.
            // A pause-brake arrives here already Coasting and eases down below.
            double target = st.WasPlaying ? session.Tempo.PlaybackSpeed : 0.0;
            if (!st.Coasting)
            {
                st.Coasting = true;
                st.Velocity = target;
            }

            // Ease exponentially into rest: the brake draws out and dies away instead of stopping on a dime.
            double a = 1 - Math.Exp(-dt / st.TailTau);
            st.Velocity += (target - st.Velocity) * a;

            if (Math.Abs(st.Velocity - target) < 0.02)
                FinishCoast(deck, st, session);
            else
            {
                if (_options.Log)
                    _log.Info($"COAST v={st.Velocity,7:F2} pos={session.Playhead.PlayPosition,7:F3}");
                session.Scratch.ScratchRate(st.Velocity);
            }
        }
    }

    /// <summary>END of a coast: hand the provider back, pause if a brake was in flight, and tidy up.</summary>
    private void FinishCoast(int deck, ScratchState st, IDeckSession session)
    {
        // One answer to "does it play on?", kept here: what the deck was doing when it was grabbed, or what PLAY said since.
        bool stop = st.PauseAtEnd;
        session.EndScratch(keepPlaying: st.WasPlaying && !stop);
        Forget(st);
        // Vinyl brake finished: the platter has "stopped" — now pause.
        if (stop) session.Transport.Pause();
        // A scratch is NOT a jog: expire the jog-recency stamps so the
        // magnetic Quantize() (armed by "recently jogged, now idle")
        // doesn't fire ~180 ms after release and SeekRelative the deck
        // up to half a beat — the post-release hop to "a place the
        // timeline wasn't". The deck stays exactly where it coasted to.
        _recency.ClearAfterScratchEnd(deck == 0);
        if (_options.Log)
            _log.Info($"END  pos={session.Playhead.PlayPosition,7:F3}");
    }
}
