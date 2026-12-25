using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>PLAY was pressed on a deck whose track is still loading: the deck starts the new track the moment it lands.
/// Republished on every blink tick while it waits, so the PLAY light and the screen blink together. State: a late subscriber
/// is told whether the deck is waiting.</summary>
/// <param name="FlashOn">The lit half of the blink; false whenever the deck is not waiting.</param>
public readonly record struct DeckPlayWaitingChanged(int Deck, bool Waiting, bool FlashOn) : IStateEvent
{
    public int Slot => Deck;
}
