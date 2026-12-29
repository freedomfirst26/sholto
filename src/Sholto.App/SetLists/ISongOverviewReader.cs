using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Reads a song's waveform scaled down to a few columns.</summary>
public interface ISongOverviewReader
{
    /// <summary>Null when the song is not in the library or has no stored analysis.</summary>
    Task<SongOverview?> ReadAsync(Guid trackId, int columns);
}
