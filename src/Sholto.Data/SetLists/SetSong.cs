namespace Sholto.Data.SetLists;

/// <summary>One place in a set. The same song may hold several places, so each has its own <paramref name="EntryId"/>.
/// <paramref name="ToNext"/> is null on the last song.</summary>
public sealed record SetSong(Guid EntryId, SongProfile Song, SetJoin? ToNext);
