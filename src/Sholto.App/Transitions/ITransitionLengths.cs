namespace Sholto.App.Transitions;

/// <summary>Works out how long a phrase transition should be, so that the two tracks' phrases finish together.</summary>
public interface ITransitionLengths
{
    /// <summary>The bars from <paramref name="plan"/>'s line to its OUT marker: 4, 8, 16 or 32. Read from the decks'
    /// sections as they are now. Allocates nothing.</summary>
    int AutoBars(TransitionPlan plan);
}
