namespace Sholto.Data.Transitions;

/// <summary>How long a phrase transition lasts, from the IN marker to the OUT marker. Every value but <see cref="Auto"/>
/// is its number of bars. <see cref="Auto"/>: the App picks one of the others, so both tracks' phrases finish together.</summary>
public enum TransitionLength
{
    Auto = 0,
    Four = 4,
    Eight = 8,
    Sixteen = 16,
    ThirtyTwo = 32,
}
