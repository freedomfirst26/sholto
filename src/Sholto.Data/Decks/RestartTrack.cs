using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Jump a deck back to the start of its track (Shift + CUE).</summary>
public readonly record struct RestartTrack(int Deck, Origin Origin) : IDeckCommand;
