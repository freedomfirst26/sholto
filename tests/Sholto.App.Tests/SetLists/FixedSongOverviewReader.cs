using Sholto.App.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>Answers every song with an overview as wide as asked.</summary>
internal sealed class FixedSongOverviewReader : ISongOverviewReader
{
    public Task<SongOverview?> ReadAsync(Guid trackId, int columns) =>
        Task.FromResult<SongOverview?>(new SongOverview(new float[columns], new float[columns], new float[columns]));
}
