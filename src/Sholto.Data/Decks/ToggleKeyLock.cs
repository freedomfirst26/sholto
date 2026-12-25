using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Flip a deck's Key lock.</summary>
public readonly record struct ToggleKeyLock(int Deck, Origin Origin) : IDeckCommand;
