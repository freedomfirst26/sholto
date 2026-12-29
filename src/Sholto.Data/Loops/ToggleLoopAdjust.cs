using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>IN ADJUST / OUT ADJUST (only with a loop running): the jog then moves that edge of the loop in
/// fine steps, never snapped, and touching the jog does not scratch. The same chord again ends it, the other
/// edge's chord switches to that edge, and the loop ending ends it too.</summary>
public readonly record struct ToggleLoopAdjust(int Deck, LoopEdge Edge, Origin Origin) : IDeckCommand;
