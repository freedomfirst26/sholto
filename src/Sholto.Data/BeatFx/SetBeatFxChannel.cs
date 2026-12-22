using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Choose which deck the Beat FX unit plays on (CH SELECT).</summary>
public readonly record struct SetBeatFxChannel(BeatFxChannel Channel, Origin Origin) : ICommand;
