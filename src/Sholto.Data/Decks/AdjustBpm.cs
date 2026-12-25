using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Move a deck's BPM by <see cref="Delta"/> (the tune editor's BPM steppers and arrow keys).</summary>
public readonly record struct AdjustBpm(int Deck, double Delta, Origin Origin) : IDeckCommand;
