using Sholto.Data.Messaging;

namespace Sholto.Data.BeatFx;

/// <summary>Raise (<see cref="Steps"/> &gt; 0) or lower (&lt; 0) the Beat FX unit's level by one level step per step
/// (the step size is an App option, <c>BeatFxOptions.LevelStep</c>); the result is clamped to 0..1.</summary>
public readonly record struct NudgeBeatFxLevel(int Steps, Origin Origin) : ICommand;
