using Sholto.App.Library.Markers;
using Sholto.Data.Cues;

namespace Sholto.App.Audio.Tests.Loading;

/// <summary>Every track has one saved hot cue: pad 1, at <see cref="PositionSec"/>.</summary>
internal sealed class OneCueStore : IHotCueStore
{
    public const double PositionSec = 10;

    public Task<IReadOnlyList<HotCue>> ListAsync(Guid trackId) =>
        Task.FromResult<IReadOnlyList<HotCue>>([new HotCue(0, PositionSec, default)]);

    public Task SetAsync(Guid trackId, HotCue cue) => Task.CompletedTask;

    public Task DeleteAsync(Guid trackId, int pad) => Task.CompletedTask;
}
