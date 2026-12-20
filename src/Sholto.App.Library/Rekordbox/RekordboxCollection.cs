namespace Sholto.App.Library.Rekordbox;

/// <summary>What a rekordbox XML export holds that Sholto imports: the collection's songs and its playlists.</summary>
public sealed record RekordboxCollection(IReadOnlyList<RekordboxTrack> Tracks, IReadOnlyList<RekordboxPlaylist> Playlists);
