using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Put a deck back in its track's own key.</summary>
public readonly record struct ResetKeyShift(int Deck, Origin Origin) : IDeckCommand;
