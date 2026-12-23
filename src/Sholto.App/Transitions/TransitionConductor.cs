using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="ITransitionConductor"/>. Each frame, in order: cancel when the DJ took over; follow
/// the outgoing deck (re-plan after a jump); start the incoming deck silently <see cref="TransitionOptions.PreRollBars"/>
/// before the line, tempo- and bar-locked; keep it locked and on its planned bar; hand the line and the window to
/// the automation; publish <see cref="TransitionChanged"/> when anything shown changed.
/// <para>A planned join runs the same way on its own bars. When the DJ takes over inside its window the transition is
/// done and both decks carry on as they are.</para>
/// <para>The magnet aligns bar phase only (it wraps at half a bar), so the conductor also checks the incoming deck
/// is on the right whole bar. When the magnet's lock breaks the conductor re-syncs the incoming deck on the same
/// frame, so the magnet's own centre-zone snap never gets the dwell it needs to seek the outgoing deck.</para></summary>
public sealed class TransitionConductor : ITransitionConductor
{
    private const int Order = 5;

    // A whole-bar seek has landed once the deck moved at least this share of the seek.
    private const double SeekLandedShare = 0.5;

    // Frames to wait for a whole-bar seek to land before checking again.
    private const int SeekLandFrames = 2;

    private readonly IDecks _decks;
    private readonly IDeckBars _bars;
    private readonly ITransitionPlanFactory _plans;
    private readonly ITransitionAutomation _automation;
    private readonly IMagnetSnap _magnet;
    private readonly ITakeOverWatch _takeOver;
    private readonly ITransitionChangedFactory _changes;
    private readonly IFrameClock _clock;
    private readonly IEventPublisher _publisher;
    private readonly ILog _log;
    private readonly int _preRollBars;
    private readonly double _barToleranceBars;
    private readonly double _barReadToleranceBars;
    private readonly TimeSpan _refusedHold;

    private TransitionStage _stage = TransitionStage.Idle;
    private TransitionPlan? _plan;
    private int _refusedToDeck = -1;
    private TransitionRefusal _why;
    private DateTime _refusedAt;

    private bool _started;

    // A whole-bar correction in flight on the incoming deck.
    private bool _seekPending;
    private double _seekFromSec, _seekSec;
    private int _seekFrames;

    private bool _published;
    private TransitionChanged _last;

    public TransitionConductor(IDecks decks, IDeckBars bars, ITransitionPlanFactory plans, ITransitionAutomation automation,
        IMagnetSnap magnet, ITakeOverWatch takeOver, ITransitionChangedFactory changes, IFrameClock clock, IEventPublisher publisher,
        IOptions<TransitionOptions> options, ILog log)
    {
        _log = log;
        _decks = decks;
        _bars = bars;
        _plans = plans;
        _automation = automation;
        _magnet = magnet;
        _takeOver = takeOver;
        _changes = changes;
        _clock = clock;
        _publisher = publisher;
        var o = options.Value;
        _preRollBars = o.PreRollBars;
        _barToleranceBars = o.BarCheckToleranceBars;
        _barReadToleranceBars = o.BarReadToleranceBars;
        _refusedHold = TimeSpan.FromSeconds(o.RefusedHoldSec);
    }

    public TransitionStage Stage => _stage;

    public TransitionRefusal Why => _stage == TransitionStage.Refused ? _why : TransitionRefusal.None;

    public void Arm(int toDeck, PlannedJoin join)
    {
        if (toDeck is not (0 or 1)) return;
        if (_stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running) return;
        Queue(toDeck, join);
    }

    public void Cancel(int toDeck)
    {
        if (_stage is TransitionStage.Armed or TransitionStage.PreRoll && _plan!.ToDeck == toDeck) Cancel();
    }

    public void Start()
    {
        _clock.Subscribe(this, Order);
        Publish();
    }

    public void Handle(in QueueTransition command)
    {
        int toDeck = command.ToDeck;
        if (toDeck is not (0 or 1)) return;
        if (_stage is TransitionStage.Armed or TransitionStage.PreRoll)
        {
            // Again on the queued deck cancels; the other deck is the playing one, so a press there means nothing.
            Cancel(toDeck);
            return;
        }
        if (_stage == TransitionStage.Running) return;
        Queue(toDeck, null);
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

    private void Queue(int toDeck, PlannedJoin? join)
    {
        // What BEAT SYNC on a paused deck does: tempo only. The fader range cannot be read, so the plan factory
        // refuses afterwards when the match fell short.
        MatchTempo(toDeck);
        Info($"queue requested: deck {toDeck + 1} in, deck {2 - toDeck} out");
        var outcome = Plan(toDeck, join);
        if (outcome.Plan is null)
        {
            Refuse(toDeck, outcome.Why);
            return;
        }
        Arm(outcome.Plan);
    }

    /// <summary>A plan for the join's bars, or for the next phrase line without one. Planning again passes the plan's own
    /// join, so a planned bar is never swapped for a phrase line.</summary>
    private TransitionPlanOutcome Plan(int toDeck, PlannedJoin? join) =>
        join is { } planned ? _plans.Create(toDeck, planned) : _plans.Create(toDeck);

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
        _plan = plan;
        _stage = TransitionStage.Armed;
        _why = TransitionRefusal.None;
        _takeOver.Baseline(plan);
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
        if (_takeOver.TookOver(plan, _started))
        {
            Cancel();
            return;
        }

        double barA = _bars.Bar(plan.FromDeck);
        if (barA >= plan.FromBar - _barReadToleranceBars)
        {
            // Reached the line before the incoming deck could pre-roll (its entry is too early in the track):
            // start it on the line. Past the line by more than the tolerance is a jump: plan again.
            if (barA - plan.FromBar <= _barToleranceBars) StartLate(plan, barA);
            else Replan(plan);
            return;
        }
        if (plan.FromBar - barA > _decks.DeckFor(plan.FromDeck).PhraseGrid.PhraseBars && Plan(plan.ToDeck, plan.Join).Plan != plan)
        {
            // A jump back, a hot cue or a grid nudge left the line more than a phrase away. (A press just before a line
            // plans the line after, also more than a phrase away: then a new plan comes out the same and this one stands.)
            Replan(plan);
            return;
        }

        if (barA < plan.FromBar - _preRollBars - _barReadToleranceBars) return;
        double barB = plan.ToBar - (plan.FromBar - barA);
        if (_bars.Seconds(plan.ToDeck, barB) < 0) return;
        StartPreRoll(plan, barB);
    }

    private void FramePreRoll()
    {
        var plan = _plan!;
        if (_takeOver.TookOver(plan, _started))
        {
            Cancel();
            return;
        }

        double barA = _bars.Bar(plan.FromDeck);
        if (barA >= plan.FromBar - _barReadToleranceBars)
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
        if (plan.Join is not null && _takeOver.TookOver(plan, _started))
        {
            // The room hears both decks now: let go of them as they are. Restore would pause the incoming one.
            Info("taken over in the window: both decks carry on");
            Finish(plan);
            return;
        }
        KeepLocked(plan);
        if (!_automation.Advance(plan, _bars.Bar(plan.FromDeck) - plan.FromBar)) return;
        Finish(plan);
    }

    private void Finish(TransitionPlan plan)
    {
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
        var outcome = Plan(plan.ToDeck, plan.Join);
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
        if (!_takeOver.HoldsQueuedTrack(to)) return;
        if (to.Loading.IsPlaying) to.TogglePlay();
        SeekTo(to, _takeOver.CueSec);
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

    private TransitionChanged Snapshot() => _stage switch
    {
        TransitionStage.Idle => _changes.CreateIdle(),
        TransitionStage.Refused => _changes.CreateRefused(_refusedToDeck, _why),
        _ => _changes.Create(_stage, _plan!),
    };
}
