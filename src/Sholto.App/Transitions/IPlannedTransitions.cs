using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>The phrase transition as the set player uses it: on bars planned beforehand.</summary>
public interface IPlannedTransitions
{
    /// <summary>Where the transition stands now.</summary>
    TransitionStage Stage { get; }

    /// <summary>Why the last one was refused; None unless <see cref="Stage"/> is Refused.</summary>
    TransitionRefusal Why { get; }

    /// <summary>Queue <paramref name="toDeck"/> on the planned bars. Ignored while a transition is armed, in pre-roll or running.</summary>
    void Arm(int toDeck, PlannedJoin join);

    /// <summary>Drop the queued transition. Ignored unless <paramref name="toDeck"/> is armed or in pre-roll.</summary>
    void Cancel(int toDeck);
}
