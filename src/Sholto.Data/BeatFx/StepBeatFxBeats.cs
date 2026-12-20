namespace Sholto.Data.BeatFx;

/// <summary>Halve (<see cref="Steps"/> = -1) or double (+1) the beats of the Beat FX unit's selected effect, clamped to that
/// effect's range. Unlike the shared <see cref="ChangeBeatFxLength"/> (the BEAT arrows), this always steers the Beat FX
/// unit, never a pad effect: it is the on-screen − / +.</summary>
public readonly record struct StepBeatFxBeats(int Steps, Origin Origin) : ICommand;
