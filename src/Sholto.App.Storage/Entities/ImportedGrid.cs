namespace Sholto.App.Storage.Entities;

/// <summary>
/// A steady-tempo beatgrid brought in by a library import (rekordbox), one per track; the latest import
/// wins. Kept apart from <see cref="GridAdjustment"/>: an offset only means something against the analysed
/// grid, which may not exist yet at import time, so the grid is stored as-is and turned into an ordinary
/// adjustment the first time the song's analysis lands.
/// </summary>
internal sealed class ImportedGrid
{
    public Guid TrackId { get; set; }

    /// <summary>The imported constant tempo.</summary>
    public double Bpm { get; set; }

    /// <summary>The first downbeat (beat 1 of a bar), in track seconds.</summary>
    public double DownbeatSec { get; set; }

    public DateTime ImportedAt { get; set; }

    public Track Track { get; set; } = null!;
}
