using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Move a deck's playhead to a time in the track, in seconds (clamped to the track).</summary>
public readonly record struct SeekDeck(int Deck, double Seconds, Origin Origin) : IDeckCommand;
