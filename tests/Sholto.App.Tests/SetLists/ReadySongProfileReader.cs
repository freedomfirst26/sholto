using Sholto.App.SetLists;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.SetLists;

/// <summary>Every song is ready at 120 BPM. Fails when it is not asked on the app thread.</summary>
internal sealed class ReadySongProfileReader(IAppThread appThread) : ISongProfileReader
{
    private readonly IAppThread _appThread = appThread;

    public Task<IReadOnlyList<SongProfile>> ReadAsync(IReadOnlyList<Guid> trackIds)
    {
        if (!_appThread.IsCurrent) throw new InvalidOperationException("not on the app thread");
        return Task.FromResult<IReadOnlyList<SongProfile>>(trackIds
            .Select(id => new SongProfile(id, SongProfileState.Ready) { Bpm = 120, BarPeriodSec = 2, FirstDownbeatSec = 0.5, TotalBars = 184 })
            .ToArray());
    }
}
