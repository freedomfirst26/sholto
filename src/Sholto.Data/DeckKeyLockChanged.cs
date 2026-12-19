namespace Sholto.Data;

/// <summary>A deck's Key lock is on or off. State.</summary>
public readonly record struct DeckKeyLockChanged(int Deck, bool On) : IStateEvent
{
    public int Slot => Deck;
}
