using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Headphones MIX knob position: 0 (fully CUE, only the cued decks in the phones) to 1 (fully MASTER, only the master
/// mix in the phones); in between a blend.</summary>
public readonly record struct SetHeadphoneMix(double Position, Origin Origin) : ICommand;
