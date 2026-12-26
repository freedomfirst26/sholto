using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Move a deck's key up (positive) or down by <paramref name="Semitones"/>, from where it is now.</summary>
public readonly record struct ShiftKey(int Deck, int Semitones, Origin Origin) : IDeckCommand;
