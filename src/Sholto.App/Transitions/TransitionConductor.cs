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
/// the automation; publish <see cref="TransitionChanged"/> when anything shown changed. The settings are locked on the line and
/// go back to their defaults when the transition is over.
/// <para>While mixing both decks are heard, so nothing is put back: an outgoing deck that stops or runs out ends the
/// transition early, a stopped incoming deck, a scratch, a loop or a jump of the outgoing deck cancels it with both decks as
/// they are, and a jog nudge or a new tempo on the incoming deck only stops the conductor from pulling the decks together
/// again.</para>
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
    private readonly ITransitionSettingsStore _settings;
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

    // While mixing: how far past the line the outgoing deck was on the last frame, and when that was.
    private double _barsIn;
    private DateTime _barsInAt;

    // While mixing: the magnet was told that the incoming deck's tempo is the DJ's.
    private bool _yielded;

    // A whole-bar correction in flight on the incoming deck.
    private bool _seekPending;
    private double _seekFromSec, _seekSec;
    private int _seekFrames;

    private bool _published;
    private TransitionChanged _last;

    public TransitionConductor(IDecks decks, IDeckBars bars, ITransitionPlanFactory plans, ITransitionAutomation automation, ITransitionSettingsStore settings,
        IMagnetSnap magnet, ITakeOverWatch takeOver, ITransitionChangedFactory changes, IFrameClock clock, IEventPublisher publisher,
        IOptions<TransitionOptions> options, ILog log)
    {
        _log = log;
        _decks = decks;
        _bars = bars;
        _plans = plans;
        _automation = automation;
        _settings = settings;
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
        if (plan.FromBar - barA > _decks.DeckFor(plan.FromDeck).PhraseGrid.PhraseBars && _plans.Create(plan.ToDeck).Plan != plan)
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
                RunFromLine(barA - plan.FromBar);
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
        _automation.Advance(plan, barA - plan.FromBar);
    }

    private void FrameRunning()
    {
        var plan = _plan!;
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        if (!_takeOver.HoldsQueuedTrack(to) || !to.Loading.IsPlaying)
        {
            LetGo("incoming deck stopped");
            return;
        }
        if (!from.IsLoaded || !from.Loading.IsPlaying)
        {
            Finish(plan);   // paused by hand or out of track: the incoming deck has the floor
            return;
        }
        double barsIn = _bars.Bar(plan.FromDeck) - plan.FromBar;
        if (_takeOver.TookOverMix(plan) || OutgoingJumped(plan, barsIn))
        {
            LetGo("the DJ took over");
            return;
        }
        _barsIn = barsIn;
        _barsInAt = _clock.Now;

        // Asked every frame, before the lock is taken again: the incoming deck's tempo may be the DJ's now.
        bool tookTempo = _takeOver.TookTempo(plan, _magnet.IsLocked);
        if (tookTempo && !_yielded)
        {
            // The decks are still in time at that moment, so the magnet's own snap would put the old tempo back.
            _yielded = true;
            _magnet.Yield(plan.ToDeck);
        }
        if (!_takeOver.Jogged && !tookTempo) KeepLocked(plan);
        _takeOver.AcceptTempo(plan);
        // A bar placed exactly on the line may read a hair short of it.
        if (_automation.Advance(plan, Math.Max(0, barsIn))) Finish(plan);
    }

    private void RunFromLine(double barsIn)
    {
        _settings.Lock();
        _takeOver.BaselineTempo(_plan!);
        _yielded = false;
        _stage = TransitionStage.Running;
        _barsIn = barsIn;
        _barsInAt = _clock.Now;
        FrameRunning();
    }

    /// <summary>The outgoing deck moved further than the time since the last frame explains: a hot cue or a beat jump.</summary>
    private bool OutgoingJumped(TransitionPlan plan, double barsIn)
    {
        double period = _bars.Seconds(plan.FromDeck, 1) - _bars.Seconds(plan.FromDeck, 0);
        double played = period > 0 ? (_clock.Now - _barsInAt).TotalSeconds / period : 0;
        return Math.Abs(barsIn - _barsIn - played) > _barToleranceBars;
    }

    private void Finish(TransitionPlan plan)
    {
        _automation.Finish(plan);
        _settings.Reset();
        _stage = TransitionStage.Done;
        Info("done");
    }

    /// <summary>End a running mix without touching either deck's transport: every automation value back to neutral.</summary>
    private void LetGo(string why)
    {
        Info("let go: " + why);
        _automation.Abort(_plan!);
        _settings.Reset();
        _stage = TransitionStage.Cancelled;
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
        RunFromLine(barA - plan.FromBar);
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
        _settings.Reset();
        _stage = TransitionStage.Cancelled;
        Publish();
    }

    /// <summary>The outgoing deck jumped: put the incoming deck back as it was and plan from where it is now.</summary>
    private void Replan(TransitionPlan plan)
    {
        Info("outgoing deck jumped: planning again");
        Restore(plan);
        var outcome = _plans.Create(plan.ToDeck);
        if (outcome.Plan is null)
        {
            _settings.Reset();
            Refuse(plan.ToDeck, outcome.Why);
        }
        else
        {
            Arm(outcome.Plan);   // the DJ's settings stay
        }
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
