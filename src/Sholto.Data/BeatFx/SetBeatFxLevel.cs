using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Set the Beat FX unit's LEVEL/DEPTH, the wet/dry mix, from 0 (dry) to 1 (full wet). The App clamps
/// <see cref="Level"/> to 0..1.</summary>
public readonly record struct SetBeatFxLevel(double Level, Origin Origin) : ICommand;
