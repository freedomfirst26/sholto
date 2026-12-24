namespace Sholto.App.Transitions;

/// <summary>Moves the stems the DJ picked through a phrase transition, and nothing else: no volume, EQ, filter or
/// crossfader. All calls come from the conductor on the app thread.</summary>
public interface ITransitionStems
{
    /// <summary>The incoming deck is about to start: from here on a stem the DJ touches is the DJ's.</summary>
    void Begin(TransitionPlan plan);

    /// <summary>Each frame from the pre-roll on: <paramref name="barsIn"/> bars past the IN marker (negative before it) of
    /// a transition <paramref name="lengthBars"/> bars long.</summary>
    void Advance(TransitionPlan plan, double barsIn, int lengthBars);

    /// <summary>The OUT marker: the incoming deck's stems are all in, and the ones that left the outgoing deck stay off,
    /// with that deck's own stem switches showing it.</summary>
    void Arrive(TransitionPlan plan);

    /// <summary>Called off, or one of the decks stopped: every stem the transition took away comes back.</summary>
    void GiveBack(TransitionPlan plan);

    /// <summary>The DJ took over with both decks playing: what is heard stays as it is, and a stem on its way settles on
    /// the side it was closer to. What is off shows on that deck's own stem switches.</summary>
    void LeaveAsHeard(TransitionPlan plan);
}
