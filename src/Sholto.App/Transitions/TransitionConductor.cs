using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Performance;
using Sholto.Data;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="ITransitionConductor"/>. Each frame, in order: cancel when the DJ took over; follow
/// the outgoing deck (re-plan after a jump); start the incoming deck silently <see cref="TransitionOptions.PreRollBars"/>
/// before the line, tempo- and bar-locked; keep it locked and on its planned bar; hand the line and the window to
/// the automation; publish <see cref="TransitionChanged"/> when anything shown changed.
/// <para>The magnet aligns bar phase only (it wraps at half a bar), so the conductor also checks the incoming deck
/// is on the right whole bar. When the magnet's lock breaks the conductor re-syncs the incoming deck on the same
/// frame, so the magnet's own centre-zone snap never gets the dwell it needs to seek the outgoing deck.</para></summary>
public sealed class TransitionConductor : ITransitionConductor
{
    private const int Order = 5;

    // A bar read from a whole-sample position is off by up to half a sample (about 5e-6 bar at 124 BPM), so a
    // deck placed on bar 16 can read 15.99999. Comparisons give way by this much: far above that, far below a frame.
    private const double BarEpsilon = 1e-4;

    // A whole-bar seek has landed once the deck moved at least this share of the seek.
    private const double SeekLandedShare = 0.5;

    // Frames to wait for a whole-bar seek to land before checking again.
    private const int SeekLandFrames = 2;

    // The blink is lit for this share of its period.
    private const double FlashDuty = 0.5;

    private readonly IDecks _decks;
    private readonly IDeckBars _bars;
    private readonly ITransitionPlanFactory _plans;
    private readonly ITransitionAutomation _automation;
    private readonly IMagnetSnap _magnet;
    private readonly IJogRecencyReader _recency;
    private readonly IFrameClock _clock;
    private readonly IEventPublisher _publisher;
    private readonly ILog _log;
    private readonly int _preRollBars;
    private readonly double _barToleranceBars;
    private readonly double _armedBlinkBeats;
    private readonly double _preRollBlinkBeats;
    private readonly TimeSpan _refusedHold;

    private TransitionStage _stage = TransitionStage.Idle;
    private TransitionPlan? _plan;
    private int _refusedToDeck = -1;
    private TransitionRefusal _why;
    private DateTime _refusedAt;

    // What the DJ had when the transition was queued; a change is the DJ taking over.
    private double _cueSec;
    private Track? _toTrack;
    private DateTime _queuedAt;
    private LoopRegion? _fromLoop, _toLoop;
    private bool _started;

    // A whole-bar correction in flight on the incoming deck.
    private bool _seekPending;
    private double _seekFromSec, _seekSec;
    private int _seekFrames;

    private bool _published;
    private TransitionChanged _last;

    public TransitionConductor(IDecks decks, IDeckBars bars, ITransitionPlanFactory plans, ITransitionAutomation automation,
        IMagnetSnap magnet, IJogRecencyReader recency, IFrameClock clock, IEventPublisher publisher,
        IOptions<TransitionOptions> options, ILog log)
    {
        _log = log;
        _decks = decks;
        _bars = bars;
        _plans = plans;
        _automation = automation;
        _magnet = magnet;
        _recency = recency;
        _clock = clock;
        _publisher = publisher;
        var o = options.Value;
        _preRollBars = o.PreRollBars;
        _barToleranceBars = o.BarCheckToleranceBars;
        _armedBlinkBeats = o.ArmedBlinkBeats;
        _preRollBlinkBeats = o.PreRollBlinkBeats;
        _refusedHold = TimeSpan.FromSeconds(o.RefusedHoldSec);
    }

    public TransitionStage Stage => _stage;

    public void Start()
    {
        _clock.Subscribe(this, Order);
        Publish();
    }

    public void Toggle(int toDeck)
    {
        if (toDeck is not (0 or 1)) return;
        if (_stage is TransitionStage.Armed or TransitionStage.PreRoll)
        {
            // Again on the queued deck cancels; the other deck is the playing one, so a press there means nothing.
            if (_plan!.ToDeck == toDeck) Cancel();
            return;
        }
        if (_stage == TransitionStage.Running) return;
        Queue(toDeck);
    }

    public void OnFrame(DateTime now)
    {
        switch (_stage)
        {
            case TransitionStage.Refused:
                if (_clock.Now - _refusedAt >= _refusedHold) _stage = TransitionStage.Idle;
                break;
            case TransitionStage.Armed:
                FrameArmed();
                break;
            case TransitionStage.PreRoll:
                FramePreRoll();
                break;
            case TransitionStage.Running:
                FrameRunning();
                break;
        }
        Publish();
    }

    // ---- Queue ---------------------------------------------------------------------------------------------

    private void Queue(int toDeck)
    {
        // What BEAT SYNC on a paused deck does: tempo only. The fader range cannot be read, so the plan factory
        // refuses afterwards when the match fell short.
        MatchTempo(toDeck);
        Info($"queue requested: deck {toDeck + 1} in, deck {2 - toDeck} out");
        var outcome = _plans.Create(toDeck);
        if (outcome.Plan is null)
        {
            Refuse(toDeck, outcome.Why);
            return;
        }
        Arm(outcome.Plan);
    }

    private void MatchTempo(int toDeck)
    {
        var from = _decks.DeckFor(1 - toDeck);
        var to = _decks.DeckFor(toDeck);
        if (!from.HasAnalysis || !to.HasAnalysis) return;
        if (!from.Loading.IsPlaying || to.Loading.IsPlaying) return;
        if (from.EffectiveBpm <= 0) return;
        to.MatchEffectiveBpm(from.EffectiveBpm);
    }

    private void Arm(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        _plan = plan;
        _stage = TransitionStage.Armed;
        _why = TransitionRefusal.None;
        _cueSec = to.PlaybackSeconds;
        _toTrack = to.LoadedTrack;
        _queuedAt = _clock.Now;
        _fromLoop = from.Looping.ActiveLoop;
        _toLoop = to.Looping.ActiveLoop;
        _started = false;
        _seekPending = false;
        Info($"plan: deck {plan.ToDeck + 1} in at bar {plan.ToBar}, exit deck {plan.FromDeck + 1} line bar {plan.FromBar}, "
            + $"pre-roll from bar {plan.FromBar - _preRollBars}, now bar {_bars.Bar(plan.FromDeck):0.0}");
        Publish();
    }

    private void Refuse(int toDeck, TransitionRefusal why)
    {
        _plan = null;
        _stage = TransitionStage.Refused;
        _refusedToDeck = toDeck;
        _why = why;
        _refusedAt = _clock.Now;
        Info($"refused: deck {toDeck + 1}, {why}");
        Publish();
    }

    // ---- Frames --------------------------------------------------------------------------------------------

    private void FrameArmed()
    {
        var plan = _plan!;
        if (TookOver(plan))
        {
            Cancel();
            return;
        }

        double barA = _bars.Bar(plan.FromDeck);
        if (barA >= plan.FromBar - BarEpsilon)
        {
            // Reached the line before the incoming deck could pre-roll (its entry is too early in the track):
            // start it on the line. Past the line by more than the tolerance is a jump: plan again.
            if (barA - plan.FromBar <= _barToleranceBars) StartLate(plan, barA);
            else Replan(plan);
            return;
        }
        if (plan.FromBar - barA > _decks.DeckFor(plan.FromDeck).PhraseGrid.PhraseBars)
        {
            // A jump back, a hot cue or a grid nudge left the line more than a phrase away.
            Replan(plan);
            return;
        }

        if (barA < plan.FromBar - _preRollBars - BarEpsilon) return;
        double barB = plan.ToBar - (plan.FromBar - barA);
        if (_bars.Seconds(plan.ToDeck, barB) < 0) return;
        StartPreRoll(plan, barB);
    }

    private void FramePreRoll()
    {
        var plan = _plan!;
        if (TookOver(plan))
        {
            Cancel();
            return;
        }

        double barA = _bars.Bar(plan.FromDeck);
        if (barA >= plan.FromBar - BarEpsilon)
        {
            if (barA - plan.FromBar <= _barToleranceBars)
            {
                Info($"line reached: deck {plan.ToDeck + 1} opened, bar {barA:0.0}");
                _stage = TransitionStage.Running;
                FrameRunning();
            }
            else
            {
                Replan(plan);
            }
            return;
        }
        if (barA < plan.FromBar - _preRollBars - _barToleranceBars)
        {
            // The outgoing deck jumped back out of the pre-roll.
            Replan(plan);
            return;
        }

        UpdateSeekPending(plan);
        KeepLocked(plan);
        CheckWholeBar(plan, barA);
    }

    private void FrameRunning()
    {
        var plan = _plan!;
        KeepLocked(plan);
        if (!_automation.Advance(plan, _bars.Bar(plan.FromDeck) - plan.FromBar)) return;
        _automation.Finish(plan);
        _stage = TransitionStage.Done;
    }

    private void StartPreRoll(TransitionPlan plan, double barB)
    {
        Info($"pre-roll: deck {plan.ToDeck + 1} starts silent at bar {barB:0.0}");
        _automation.Begin(plan);
        StartIncoming(plan, barB);
        _stage = TransitionStage.PreRoll;
    }

    private void StartLate(TransitionPlan plan, double barA)
    {
        Info($"line reached before pre-roll: deck {plan.ToDeck + 1} opened on the line, bar {barA:0.0}");
        _automation.Begin(plan);
        StartIncoming(plan, plan.ToBar + (barA - plan.FromBar));
        _stage = TransitionStage.Running;
        FrameRunning();
    }

    private void StartIncoming(TransitionPlan plan, double barB)
    {
        var to = _decks.DeckFor(plan.ToDeck);
        SeekTo(to, _bars.Seconds(plan.ToDeck, barB));
        if (!to.Loading.IsPlaying) to.TogglePlay();
        _started = true;
        _seekPending = false;
        KeepLocked(plan);
    }

    /// <summary>Lock the incoming deck to the outgoing one whenever the magnet is not holding it, on this frame.</summary>
    private void KeepLocked(TransitionPlan plan)
    {
        if (_magnet.IsLocked) return;
        if (!_decks.DeckFor(plan.ToDeck).Loading.IsPlaying) return;
        _magnet.SyncTo(plan.ToDeck);
    }

    /// <summary>The magnet keeps bar phase; this keeps the bar: the incoming deck is where the outgoing one says
    /// it should be, to the whole bar.</summary>
    private void CheckWholeBar(TransitionPlan plan, double barA)
    {
        if (_seekPending) return;
        double expected = plan.ToBar - (plan.FromBar - barA);
        double diff = expected - _bars.Bar(plan.ToDeck);
        if (Math.Abs(diff) < _barToleranceBars) return;
        double bars = Math.Round(diff, MidpointRounding.AwayFromZero);
        if (bars == 0) return;

        var to = _decks.DeckFor(plan.ToDeck);
        double seconds = bars * to.SectionGrid.BarPeriodSec;
        _seekFromSec = to.PlaybackSeconds;
        _seekSec = seconds;
        _seekFrames = 0;
        _seekPending = true;
        to.Transport.SeekRelative(seconds);
    }

    private void UpdateSeekPending(TransitionPlan plan)
    {
        if (!_seekPending) return;
        _seekFrames++;
        double moved = _decks.DeckFor(plan.ToDeck).PlaybackSeconds - _seekFromSec;
        if (Math.Abs(moved) >= Math.Abs(_seekSec) * SeekLandedShare || _seekFrames >= SeekLandFrames) _seekPending = false;
    }

    // ---- Endings -------------------------------------------------------------------------------------------

    /// <summary>The DJ took over: the outgoing deck stopped or was unloaded, the incoming one was unloaded,
    /// loaded with another track or played or paused by hand, or either deck was jogged, scratched or looped.</summary>
    private bool TookOver(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        if (!from.IsLoaded || !from.Loading.IsPlaying) return true;
        if (!to.IsLoaded || !ReferenceEquals(to.LoadedTrack, _toTrack)) return true;
        if (to.Loading.IsPlaying != _started) return true;
        if (_recency.LastJogAt1 > _queuedAt || _recency.LastJogAt2 > _queuedAt) return true;
        if (from.IsScratching || to.IsScratching) return true;
        if (NewLoop(from.Looping.ActiveLoop, _fromLoop) || NewLoop(to.Looping.ActiveLoop, _toLoop)) return true;
        return false;
    }

    private bool NewLoop(LoopRegion? now, LoopRegion? atQueue) => now is not null && now != atQueue;

    private void Cancel()
    {
        Info("cancelled");
        Restore(_plan!);
        _stage = TransitionStage.Cancelled;
        Publish();
    }

    /// <summary>The outgoing deck jumped: put the incoming deck back as it was and plan from where it is now.</summary>
    private void Replan(TransitionPlan plan)
    {
        Info("outgoing deck jumped: planning again");
        Restore(plan);
        var outcome = _plans.Create(plan.ToDeck);
        if (outcome.Plan is null) Refuse(plan.ToDeck, outcome.Why);
        else Arm(outcome.Plan);
    }

    /// <summary>Every automation value back to neutral; an incoming deck the conductor started is paused and put
    /// back on its cue, unless it now holds another track.</summary>
    private void Restore(TransitionPlan plan)
    {
        _automation.Abort(plan);
        if (!_started) return;
        _started = false;
        _seekPending = false;
        var to = _decks.DeckFor(plan.ToDeck);
        if (!to.IsLoaded || !ReferenceEquals(to.LoadedTrack, _toTrack)) return;
        if (to.Loading.IsPlaying) to.TogglePlay();
        SeekTo(to, _cueSec);
    }

    private void SeekTo(IDeckSession deck, double seconds) => deck.Transport.SeekRelative(seconds - deck.PlaybackSeconds);

    /// <summary>The conductor runs on the app thread (frame clock), never the audio thread.</summary>
    private void Info(string message) => _log.Write(LogLevel.Info, message);

    // ---- Publishing ----------------------------------------------------------------------------------------

    private void Publish()
    {
        var e = Snapshot();
        if (_published && e == _last) return;
        _published = true;
        _last = e;
        _publisher.Publish(e);
    }

    private TransitionChanged Snapshot()
    {
        if (_stage == TransitionStage.Idle)
            return new TransitionChanged(TransitionStage.Idle, -1, -1, 0, 0, 0, 0, 0, false, TransitionRefusal.None);
        if (_stage == TransitionStage.Refused)
            return new TransitionChanged(TransitionStage.Refused, 1 - _refusedToDeck, _refusedToDeck, 0, 0, 0, 0, 0, false, _why);

        var plan = _plan!;
        int length = _automation.LengthBars;
        int barsToGo = 0, beatsToGo = 0;
        bool flash = false;
        if (_stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running)
        {
            double barA = _bars.Bar(plan.FromDeck);
            int beatsPerBar = Math.Max(1, _bars.BeatsPerBar(plan.FromDeck));
            double left = _stage == TransitionStage.Running ? length - (barA - plan.FromBar) : plan.FromBar - barA;
            barsToGo = Math.Max(0, (int)Math.Ceiling(left - BarEpsilon));
            if (barsToGo == 1) beatsToGo = Math.Max(0, (int)Math.Ceiling(left * beatsPerBar - BarEpsilon));
            if (_stage != TransitionStage.Running)
                flash = FlashOn(barA * beatsPerBar, _stage == TransitionStage.Armed ? _armedBlinkBeats : _preRollBlinkBeats);
        }
        return new TransitionChanged(_stage, plan.FromDeck, plan.ToDeck, plan.FromBar, plan.ToBar, length,
            barsToGo, beatsToGo, flash, TransitionRefusal.None);
    }

    /// <summary>Lit for the first half of every <paramref name="periodBeats"/>, on the outgoing deck's beat, so
    /// the blink keeps time with the music.</summary>
    private bool FlashOn(double beat, double periodBeats)
    {
        if (periodBeats <= 0) return true;
        double phase = beat / periodBeats;
        return phase - Math.Floor(phase) < FlashDuty;
    }
}
