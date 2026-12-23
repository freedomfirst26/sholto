namespace Sholto.App.Transitions;

/// <summary>Plans a phrase transition into <c>toDeck</c> from the other deck (<c>FromDeck = 1 - toDeck</c>),
/// or says why it cannot.</summary>
public interface ITransitionPlanFactory
{
    TransitionPlanOutcome Create(int toDeck);

    /// <summary>Plans the join's own bars instead of the next phrase line.</summary>
    TransitionPlanOutcome Create(int toDeck, PlannedJoin join);
}
