using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>Halve a deck's active loop.</summary>
public readonly record struct HalveLoop(int Deck, Origin Origin) : IDeckCommand;
