using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Decks.MarkerGrid;

/// <summary>Moves the hot cues a <see cref="GatedHotCueStore"/> has committed, as the database's remap does: a cue
/// whose write is still pending is not there to move.</summary>
internal sealed class GatedHotCueGridStore(GatedHotCueStore store) : IMarkerGridStore
{
    private readonly GatedHotCueStore _store = store;

    public async Task RemapAsync(Guid trackId, Func<double, double> map, Func<double, double, double> mapEnd)
    {
        foreach (var cue in await _store.ListAsync(trackId))
            _store.Seed(trackId, cue with { PositionSec = map(cue.PositionSec) });
    }
}
