using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>A deck's manual-loop editing state: the pending loop-in (track seconds, null when none) and the
/// loop edge the jog is adjusting (<see cref="LoopEdge.None"/> when not adjusting). State.</summary>
public readonly record struct DeckLoopEditChanged(int Deck, double? PendingInSec, LoopEdge Adjusting) : IStateEvent
{
    public int Slot => Deck;
}
