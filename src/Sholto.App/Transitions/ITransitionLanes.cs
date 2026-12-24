using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

public interface ITransitionLanes
{
    /// <summary>The gains <paramref name="barsIn"/> bars past the line (negative before it) of a transition
    /// <paramref name="lengthBars"/> bars long.</summary>
    TransitionMix Mix(TransitionShape shape, int lengthBars, double barsIn);
}
