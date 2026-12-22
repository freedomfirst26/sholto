using Sholto.Data.Cues;

namespace Sholto.App.Library.Import;

/// <summary>Everything an import brings to one song already in the library: hot cues (pad = rekordbox Num),
/// memory cues and saved loops, the load cue, and a steady-tempo beatgrid (both grid values or neither).
/// Positions are track seconds.</summary>
public sealed record TrackImport(
    Guid TrackId,
    IReadOnlyList<HotCue> HotCues,
    IReadOnlyList<ImportedPoint> Points,
    double? CuePointSec,
    double? GridBpm,
    double? GridDownbeatSec);
