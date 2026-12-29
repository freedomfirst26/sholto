using Sholto.App.SetLists;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.SetLists;

/// <summary>Knows these songs, and records what was asked and whether it was asked on the app thread.</summary>
internal sealed class FixedSongProfileReader(IAppThread appThread, params SongProfile[] songs) : ISongProfileReader
{
    private readonly IAppThread _appThread = appThread;
    private readonly SongProfile[] _songs = songs;

    public List<(IReadOnlyList<Guid> TrackIds, bool OnAppThread)> Asked { get; } = [];

    public Task<IReadOnlyList<SongProfile>> ReadAsync(IReadOnlyList<Guid> trackIds)
    {
        Asked.Add((trackIds, _appThread.IsCurrent));
        return Task.FromResult<IReadOnlyList<SongProfile>>(
            [.. trackIds.Select(id => _songs.FirstOrDefault(song => song.TrackId == id) ?? new SongProfile(id, SongProfileState.Unknown))]);
    }
}
