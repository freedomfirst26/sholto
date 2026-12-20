namespace Sholto.App.Library.Import;

/// <summary>What one <see cref="ILibraryImportStore.ApplyTracksAsync"/> call actually wrote.</summary>
public sealed record TrackImportOutcome(
    int HotCuesAdded,
    int MemoryCuesAdded,
    int SavedLoopsAdded,
    int CuePointsSet,
    int GridsStored);
