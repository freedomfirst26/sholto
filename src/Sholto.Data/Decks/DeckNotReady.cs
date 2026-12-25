using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>A press was refused because the deck is not ready for it; nothing changed. Fact: not replayed.</summary>
/// <param name="Deck">The deck asked (0 or 1).</param>
/// <param name="Reason">What is missing.</param>
public readonly record struct DeckNotReady(int Deck, DeckNotReadyReason Reason) : IEvent;
