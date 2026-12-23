namespace Sholto.App.Analysis.Stores;

/// <summary>A track's saved manual beatgrid correction: the BPM override (null = use the detected BPM) and the phase
/// offset in seconds.</summary>
public sealed record SavedGridAdjustment(double? BpmOverride, double OffsetSec);
