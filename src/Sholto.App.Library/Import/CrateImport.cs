namespace Sholto.App.Library.Import;

/// <summary>One imported playlist: the crate name and its songs, in playlist order.</summary>
public sealed record CrateImport(string Name, IReadOnlyList<Guid> TrackIds);
