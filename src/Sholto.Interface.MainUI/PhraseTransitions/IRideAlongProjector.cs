using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The ride-along: while a transition is queued, the paused incoming deck's waveform scrolls with the
/// outgoing one, showing what will be under its playhead when it comes in. Picture only.</summary>
public interface IRideAlongProjector
{
    /// <summary>Armed only, and only for <paramref name="deck"/> == <c>ToDeck</c>: the incoming track seconds that will
    /// be under the playhead, <c>ToBar - (FromBar - outgoing bar)</c> on the incoming grid. Null otherwise, or when
    /// either deck has no grid.</summary>
    double? Project(TransitionChanged t, int deck, double outgoingSec, DeckBarClock self, DeckBarClock outgoing);
}
