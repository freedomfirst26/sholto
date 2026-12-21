namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Where one rekordbox song landed in the library: the catalog song's id and path, or a null
/// <see cref="TrackId"/> and an empty <see cref="FilePath"/> when it was not found.</summary>
public sealed record RekordboxMatch(Guid? TrackId, string FilePath);
