using Sholto.App.Analysis.Harmony;

namespace Sholto.App.Audio.BatchAnalysis;

/// <summary>One progress report from a batch analysis: <paramref name="Error"/> is set only for
/// <see cref="BatchTrackState.Failed"/>; <paramref name="Bpm"/> and <paramref name="Key"/> only for
/// <see cref="BatchTrackState.Finished"/> (the key is null when it could not be told).</summary>
public readonly record struct BatchTrackProgress(string Path, BatchTrackState State, string? Error = null, double? Bpm = null, Key? Key = null);
