using Sholto.Data.Messaging;

namespace Sholto.Data.Surface;

/// <summary>Open the tune editor on a deck, or close it if it is open (a click on the BPM).</summary>
public readonly record struct ToggleTuneEditor(int Deck, Origin Origin) : IDeckCommand;
