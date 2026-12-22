using Sholto.Data.Messaging;

namespace Sholto.Data.Cues;

/// <summary>The memory cues and saved loops on a deck's loaded track, sorted by start. Shared by reference;
/// do not modify. State.</summary>
public readonly record struct DeckMemoryChanged(int Deck, MemoryPoint[] Points) : IStateEvent
{
    public int Slot => Deck;
}
