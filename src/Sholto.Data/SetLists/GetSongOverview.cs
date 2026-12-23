using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>A song's waveform scaled down to <paramref name="Columns"/> columns, or null when it has no analysis.</summary>
public readonly record struct GetSongOverview(Guid TrackId, int Columns) : IQuery<Task<SongOverview?>>;
