using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>The phrase transition's settings. State, a singleton (slot 0). <paramref name="Defaults"/> is what a reset
/// goes back to; <paramref name="Editable"/> is false from the phrase line until the transition is over.</summary>
public readonly record struct TransitionSettingsChanged(
    TransitionSettings Current, TransitionSettings Defaults, bool Editable) : IStateEvent
{
    public int Slot => 0;
}
