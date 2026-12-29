using Sholto.Data.Messaging;

namespace Sholto.Data.Loops;

/// <summary>Double a deck's active loop.</summary>
public readonly record struct DoubleLoop(int Deck, Origin Origin) : IDeckCommand;
