using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Crossfader position, 0 (full deck 1) to 1 (full deck 2).</summary>
public readonly record struct SetCrossfader(double Position, Origin Origin) : ICommand;
