using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>What <see cref="ITransitionPlanFactory.Create"/> gives: a plan, or none and the reason
/// (<see cref="TransitionRefusal.None"/> when there is a plan).</summary>
public readonly record struct TransitionPlanOutcome(TransitionPlan? Plan, TransitionRefusal Why);
