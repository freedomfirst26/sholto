using Sholto.App.Decks;

namespace Sholto.App.Transitions;

public interface ITakeOverWatch
{
    double CueSec { get; }

    void Baseline(TransitionPlan plan);

    bool TookOver(TransitionPlan plan, bool started);

    /// <summary>After the line, where both decks are heard: the DJ grabbed a platter or started a loop. A nudge on the
    /// jog wheel is not a take-over there (see <see cref="Jogged"/>), nor is a deck spinning down after PLAY: what it means is
    /// decided once it has stopped.</summary>
    bool TookOverMix(TransitionPlan plan);

    /// <summary>Either jog wheel moved since the transition was queued.</summary>
    bool Jogged { get; }

    bool HoldsQueuedTrack(IDeckSession incoming);
}
