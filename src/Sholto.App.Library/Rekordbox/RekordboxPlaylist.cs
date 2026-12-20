namespace Sholto.App.Library.Rekordbox;

/// <summary>One rekordbox playlist. <see cref="FolderPath"/> is the folders above it, outermost first (the top
/// ROOT node is not included). <see cref="TrackIds"/> are collection TrackIDs in playlist order: Location keys are
/// already resolved, and keys that match no track are dropped.</summary>
public sealed record RekordboxPlaylist(IReadOnlyList<string> FolderPath, string Name, IReadOnlyList<string> TrackIds);
