using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Step the Beat FX unit's channel: deck 1 → deck 2 → both → deck 1.</summary>
public readonly record struct CycleBeatFxChannel(Origin Origin) : ICommand;
