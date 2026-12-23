using Sholto.Data.SetLists;

namespace Sholto.App.Transitions;

/// <summary>The bars a set list planned for a transition, in place of the next phrase line. Bars count from each deck's
/// first downbeat.</summary>
public readonly record struct PlannedJoin(int FromBar, int ToBar, int LengthBars, JoinStyle Style);
