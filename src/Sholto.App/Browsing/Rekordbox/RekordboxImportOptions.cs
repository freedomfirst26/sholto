namespace Sholto.App.Browsing.Rekordbox;

/// <summary>How a rekordbox library is matched and imported, supplied via the standard
/// <c>IOptions&lt;RekordboxImportOptions&gt;</c> pipeline.</summary>
public sealed class RekordboxImportOptions
{
    /// <summary>How far, in seconds, a library song's length may be from rekordbox's TotalTime and still split a tie
    /// between same-name songs, or confirm a same-name song that shares no folder, or only a disc folder.</summary>
    public double DurationToleranceSec { get; set; } = 2.0;

    /// <summary>What a disc folder's name starts with, before its number ("CD1", "Disc 2"). Many albums have one, so sharing
    /// it does not show that two same-name songs are the same.</summary>
    public string[] DiscFolderWords { get; set; } = ["CD", "Disc", "Disk"];

    /// <summary>How far, in BPM, a grid's tempo points may drift from the first and still count as a steady tempo.</summary>
    public double ConstantTempoToleranceBpm { get; set; } = 0.05;

    /// <summary>How close, in seconds, an imported memory cue or saved loop must be to an existing one to count as the same.</summary>
    public double SamePointToleranceSec { get; set; } = 0.001;

    /// <summary>How many matched songs are written to the database in one save.</summary>
    public int BatchSize { get; set; } = 200;
}
