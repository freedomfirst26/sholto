using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>A deck command nobody gave a policy.</summary>
public readonly record struct UndecidedCommand(int Deck, Origin Origin) : IDeckCommand;
