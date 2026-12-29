namespace Sholto.App.Library.SetLists;

/// <summary>One place in a stored set. The last four are read from the library with it and never written.</summary>
public sealed record StoredSetEntry(Guid Id, Guid TrackId, string FilePath, string Title, string Artist, double DurationSec);
