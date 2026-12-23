using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>What is known about these songs, in the order asked.</summary>
public readonly record struct GetSongProfiles(IReadOnlyList<Guid> TrackIds) : IQuery<Task<IReadOnlyList<SongProfile>>>;
