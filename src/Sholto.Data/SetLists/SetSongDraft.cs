namespace Sholto.Data.SetLists;

/// <summary>One song of a set about to be saved. An empty <paramref name="EntryId"/> claims a free place already holding
/// this song, else makes a new one.</summary>
public sealed record SetSongDraft(Guid TrackId, Guid EntryId);
