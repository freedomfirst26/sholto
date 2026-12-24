namespace Sholto.Data.Transitions;

/// <summary>How a phrase transition swaps the decks. <see cref="Blend"/>: a stepped crossfade over the window, one
/// step per bar. <see cref="Cut"/>: the whole swap on the phrase line.</summary>
public enum TransitionShape
{
    Blend,
    Cut,
}
