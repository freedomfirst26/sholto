namespace Sholto.App.Transitions;

/// <summary>The rule behind <see cref="Data.Transitions.TransitionLength.Auto"/>, on numbers alone, so two loaded decks and two
/// songs of a set list get the same length.</summary>
public interface IAutoLength
{
    /// <summary>4, 8, 16 or 32 bars. <paramref name="outgoing"/> and <paramref name="incoming"/>: the bars from the IN marker to
    /// each song's next section change, null when its sections are not known. <paramref name="changeTogether"/>: the outgoing
    /// song also changes section where the incoming one does. <paramref name="room"/>: the bars left in whichever song ends
    /// first. Allocates nothing.</summary>
    int Bars(int? outgoing, int? incoming, bool changeTogether, int room);
}
