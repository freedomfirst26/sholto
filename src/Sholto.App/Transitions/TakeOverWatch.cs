using Sholto.App.Audio.Decks;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Performance;
using Sholto.Data.Timing;

namespace Sholto.App.Transitions;

public sealed class TakeOverWatch(IDecks decks, IJogRecencyReader recency, IFrameClock clock) : ITakeOverWatch
{
    private readonly IDecks _decks = decks;
    private readonly IJogRecencyReader _recency = recency;
    private readonly IFrameClock _clock = clock;

    // What the DJ had when the transition was queued; a change is the DJ taking over.
    private Track? _toTrack;
    private DateTime _queuedAt;
    private LoopRegion? _fromLoop, _toLoop;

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

    public bool Jogged => _recency.LastJogAt1 > _queuedAt || _recency.LastJogAt2 > _queuedAt;

    public bool HoldsQueuedTrack(IDeckSession incoming) =>
        incoming.IsLoaded && ReferenceEquals(incoming.LoadedTrack, _toTrack);

    private bool Grabbed(IDeckSession deck) => deck.IsScratching && !deck.IsBraking;

    private bool NewLoop(IDeckSession from, IDeckSession to) =>
        NewLoop(from.Looping.ActiveLoop, _fromLoop) || NewLoop(to.Looping.ActiveLoop, _toLoop);

    private bool NewLoop(LoopRegion? now, LoopRegion? atQueue) => now is not null && now != atQueue;
}
