namespace Sholto.App.Analysis.Stores;

/// <summary>One saved hand edit of a track's vocal bars, in track seconds.</summary>
public readonly record struct VocalRegionChange(double StartSec, double EndSec, VocalRegionEditKind Kind);
