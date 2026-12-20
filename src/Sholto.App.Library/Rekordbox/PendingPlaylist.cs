namespace Sholto.App.Library.Rekordbox;

/// <summary>A playlist as read, before its keys are resolved to TrackIDs (the collection may follow the playlists).</summary>
internal sealed record PendingPlaylist(IReadOnlyList<string> FolderPath, string Name, bool KeysAreLocations, IReadOnlyList<string> Keys);
