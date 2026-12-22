using Sholto.Data.Messaging;

namespace Sholto.Data.Tests;

public readonly record struct DeckState(int Slot, int Value) : IStateEvent;
