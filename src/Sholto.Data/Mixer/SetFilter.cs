using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>A deck's filter knob, 0 to 1 with 0.5 bypass.</summary>
public readonly record struct SetFilter(int Deck, double Position, Origin Origin) : IDeckCommand;
