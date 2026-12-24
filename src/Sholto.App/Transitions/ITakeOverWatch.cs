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

    /// <summary>The line is reached: from here on a new tempo on the incoming deck is the DJ's.</summary>
    void BaselineTempo(TransitionPlan plan);

    /// <summary>After the line: the DJ moved the incoming deck's tempo fader or chose its BPM. Stays true until the next
    /// <see cref="BaselineTempo"/>. <paramref name="locked"/>: the magnet holds that deck and sets its tempo itself.</summary>
    bool TookTempo(TransitionPlan plan, bool locked);

    /// <summary>The incoming deck's tempo as it is now is the conductor's own, not the DJ's.</summary>
    void AcceptTempo(TransitionPlan plan);

    /// <summary>Either jog wheel moved since the transition was queued.</summary>
    bool Jogged { get; }

    bool HoldsQueuedTrack(IDeckSession incoming);
}
