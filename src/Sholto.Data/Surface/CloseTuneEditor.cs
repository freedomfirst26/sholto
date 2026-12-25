using Sholto.Data.Messaging;

namespace Sholto.Data.Surface;

/// <summary>Close the tune editor on a deck.</summary>
public readonly record struct CloseTuneEditor(int Deck, Origin Origin) : IDeckCommand;
