using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>What a set list planned for the transition into <paramref name="ToDeck"/>, in place of the next phrase line: the bar
/// the outgoing song leaves on (the IN marker), the bar the incoming one enters on, and the length and stems to start from.
/// Bars count from each deck's first downbeat.</summary>
public readonly record struct PlannedJoin(int ToDeck, int FromBar, int ToBar, TransitionSettings Settings);
