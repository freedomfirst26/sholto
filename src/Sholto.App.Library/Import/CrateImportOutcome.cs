namespace Sholto.App.Library.Import;

/// <summary>What one <see cref="ILibraryImportStore.ApplyCratesAsync"/> call wrote: crates created,
/// existing crates that gained at least one song, and songs added across all crates.</summary>
public sealed record CrateImportOutcome(int Created, int Updated, int SongsAdded);
