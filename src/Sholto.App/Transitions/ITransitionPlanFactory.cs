namespace Sholto.App.Transitions;

/// <summary>Plans a phrase transition into <c>toDeck</c> from the other deck (<c>FromDeck = 1 - toDeck</c>),
/// or says why it cannot.</summary>
public interface ITransitionPlanFactory
{
    /// <summary>With a <paramref name="join"/>, its own bars: the outgoing deck leaves on the planned bar while that is ahead of it, else
    /// on its next phrase line, and the incoming deck enters on the planned bar either way.</summary>
    TransitionPlanOutcome Create(int toDeck, PlannedJoin? join = null);
}
