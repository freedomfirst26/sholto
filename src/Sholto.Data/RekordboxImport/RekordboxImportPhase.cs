namespace Sholto.Data.RekordboxImport;

/// <summary>Where the rekordbox import stands. <see cref="Idle"/>: none has run. <see cref="Reading"/>: the XML is
/// being read. <see cref="Matching"/>: rekordbox songs are being matched to the library. <see cref="Writing"/>:
/// cues, grids, ratings and crates are being saved. <see cref="Finished"/> and <see cref="Failed"/> are the two
/// endings.</summary>
public enum RekordboxImportPhase
{
    Idle,
    Reading,
    Matching,
    Writing,
    Finished,
    Failed,
}
