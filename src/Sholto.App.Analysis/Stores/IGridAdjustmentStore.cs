namespace Sholto.App.Analysis.Stores;

/// <summary>
/// Persistence port for one track's manual beatgrid correction (BPM override +
/// phase offset). Lives here for the same reason as <see cref="IKeyAnalysisStore"/>
/// — see that type's doc comment. Each correction is stamped with the grid version it was
/// made against (<c>BeatgridAnalyzer.GridVersion</c>): an offset only means something against
/// the grid it was measured on.
/// </summary>
public interface IGridAdjustmentStore
{
    /// <summary>Returns the saved adjustment for the track, or null if no adjustment has
    /// been saved or the one saved was made against a different <paramref name="gridVersion"/>
    /// (the row is kept, not deleted).</summary>
    Task<SavedGridAdjustment?> TryGetAsync(string filePath, int gridVersion);

    /// <summary>Upsert the adjustment for a track, stamped with <paramref name="gridVersion"/>.
    /// Pass bpmOverride=null to mean "use detected BPM" while still recording a phase offset.</summary>
    Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion);

    /// <summary>The steady-tempo grid a library import (rekordbox) stored for the track (bpm and first
    /// downbeat in track seconds), or null when none was imported.</summary>
    Task<ImportedGrid?> TryGetImportedAsync(string filePath);
}
