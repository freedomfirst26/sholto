namespace Sholto.App.Library.Import;

/// <summary>Writes an imported library (rekordbox) into Sholto's database in bulk. Additive and idempotent:
/// nothing the DJ already has is overwritten or removed, and applying the same batch twice writes nothing
/// the second time.</summary>
public interface ILibraryImportStore
{
    /// <summary>Apply cues, points and grids to songs already in the library, in one save. Hot cues fill
    /// empty pads only (the first of two cues on one pad wins); a memory cue or saved loop is skipped when
    /// one of the same kind starts (and ends) within <paramref name="samePointToleranceSec"/>; the cue point
    /// is set only when the song has none; a grid replaces the previously imported one. Unknown track ids
    /// are skipped. Counts only what was written.</summary>
    Task<TrackImportOutcome> ApplyTracksAsync(IReadOnlyList<TrackImport> tracks, double samePointToleranceSec);

    /// <summary>Create each crate (or find it by its trimmed name) and append, in order, the songs not
    /// already in it. Never removes a song.</summary>
    Task<CrateImportOutcome> ApplyCratesAsync(IReadOnlyList<CrateImport> crates);
}
