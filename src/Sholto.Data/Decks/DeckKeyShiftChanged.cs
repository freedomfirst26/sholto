using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>How many semitones above or below its own key a deck plays; 0 is its own. State.</summary>
public readonly record struct DeckKeyShiftChanged(int Deck, int Semitones) : IStateEvent
{
    public int Slot => Deck;
}
