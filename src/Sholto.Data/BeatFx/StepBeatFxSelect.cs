using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Move the Beat FX unit's selected effect through the catalogue (FX SELECT): <see cref="Steps"/> +1 is the next
/// effect, -1 the previous; it wraps at both ends.</summary>
public readonly record struct StepBeatFxSelect(int Steps, Origin Origin) : ICommand;
