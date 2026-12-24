using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Performance;
using Sholto.Data.Timing;

namespace Sholto.App.Transitions;

public sealed class TakeOverWatch(IDecks decks, IJogRecencyReader recency, IFrameClock clock, IOptions<TransitionOptions> options) : ITakeOverWatch
{
    // Rounding, not a tempo change.
    private const double SameBpm = 1e-6;

    private readonly IDecks _decks = decks;
    private readonly IJogRecencyReader _recency = recency;
    private readonly IFrameClock _clock = clock;
    private readonly double _touchDeadZone = options.Value.TouchDeadZone;

    // What the DJ had when the transition was queued; a change is the DJ taking over.
    private Track? _toTrack;
    private DateTime _queuedAt;
    private LoopRegion? _fromLoop, _toLoop;

    // The incoming deck's tempo after the line: where its fader was, its BPM on the last frame, and whether the DJ has it.
    private double _faderAtLine = double.NaN;
    private double _acceptedBpm;
    private bool _tookTempo;

    public double CueSec { get; private set; }

    public void Baseline(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        CueSec = to.PlaybackSeconds;
        _toTrack = to.LoadedTrack;
        _queuedAt = _clock.Now;
        _fromLoop = from.Looping.ActiveLoop;
        _toLoop = to.Looping.ActiveLoop;
    }

    /// <summary>The DJ took over: the outgoing deck stopped or was unloaded, the incoming one was unloaded,
    /// loaded with another track or played or paused by hand, or either deck was jogged, scratched or looped.</summary>
    public bool TookOver(TransitionPlan plan, bool started)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        if (!from.IsLoaded || !from.Loading.IsPlaying) return true;
        if (!HoldsQueuedTrack(to)) return true;
        if (to.Loading.IsPlaying != started) return true;
        return Jogged || from.IsScratching || to.IsScratching || NewLoop(from, to);
    }

    public bool TookOverMix(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        return Grabbed(from) || Grabbed(to) || NewLoop(from, to);
    }

    public void BaselineTempo(TransitionPlan plan)
    {
        _faderAtLine = _decks.DeckFor(plan.ToDeck).PhysicalTempoPosition;
        _tookTempo = false;
        AcceptTempo(plan);
    }

    public bool TookTempo(TransitionPlan plan, bool locked)
    {
        var to = _decks.DeckFor(plan.ToDeck);
        double fader = to.PhysicalTempoPosition;
        // A fader that was never read has no place yet: its first reading is the baseline, not a move.
        if (double.IsNaN(_faderAtLine)) _faderAtLine = fader;
        if (!double.IsNaN(fader) && Math.Abs(fader - _faderAtLine) > _touchDeadZone) _tookTempo = true;
        if (!locked && Math.Abs(to.EffectiveBpm - _acceptedBpm) > SameBpm) _tookTempo = true;
        return _tookTempo;
    }

    public void AcceptTempo(TransitionPlan plan) => _acceptedBpm = _decks.DeckFor(plan.ToDeck).EffectiveBpm;

    public bool Jogged => _recency.LastJogAt1 > _queuedAt || _recency.LastJogAt2 > _queuedAt;

    public bool HoldsQueuedTrack(IDeckSession incoming) =>
        incoming.IsLoaded && ReferenceEquals(incoming.LoadedTrack, _toTrack);

    private bool Grabbed(IDeckSession deck) => deck.IsScratching && !deck.IsBraking;

    private bool NewLoop(IDeckSession from, IDeckSession to) =>
        NewLoop(from.Looping.ActiveLoop, _fromLoop) || NewLoop(to.Looping.ActiveLoop, _toLoop);

    private bool NewLoop(LoopRegion? now, LoopRegion? atQueue) => now is not null && now != atQueue;
}
