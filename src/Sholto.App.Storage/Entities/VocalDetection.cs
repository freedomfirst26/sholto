namespace Sholto.App.Storage.Entities;

/// <summary>The vocal bars the stem step found in a track. No row means not known yet; a row with no regions means
/// scanned, none found.</summary>
internal sealed class VocalDetection
{
    public Guid TrackId { get; set; }

    /// <summary>A JSON array of [startSec, endSec] pairs.</summary>
    public string Regions { get; set; } = null!;

    /// <summary>The file's time when scanned; a different one makes the row stale.</summary>
    public long FileMtime { get; set; }

    public DateTime CreatedAt { get; set; }

    public Track Track { get; set; } = null!;
}
