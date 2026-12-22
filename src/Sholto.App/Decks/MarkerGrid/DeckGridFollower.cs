using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Browsing;
using Sholto.App.Library.Markers;
using Sholto.Data.Logging;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>See <see cref="IDeckGridFollower"/>. On a deck's <c>GridAdjusted</c>, with a catalogued track loaded: one
/// remap of the track's markers through <see cref="IMarkerGridMapping"/>, then a reload of the memory points, the hot
/// cues and the cue point, in that order. The remap joins the same queue as the cue saves at the moment of the
/// adjustment, so quick nudges and saves apply in the order made; failures are logged, never thrown.</summary>
public sealed class DeckGridFollower(
    IDecks decks, ILibrarySession library, IMarkerGridMapping mapping, IDeckTrackDataReload reload,
    IMarkerWriteQueue writes, ILog log) : IDeckGridFollower
{
    private readonly IDecks _decks = decks;
    private readonly ILibrarySession _library = library;
    private readonly IMarkerGridMapping _mapping = mapping;
    private readonly IDeckTrackDataReload _reload = reload;
    private readonly IMarkerWriteQueue _writes = writes;
    private readonly ILog _log = log;
    private IMarkerGridStore? _store;
    private Task _work = Task.CompletedTask;

    public void Attach(IMarkerGridStore store)
    {
        if (_store is not null) return;
        _store = store;
        _decks.Deck1.Beatgrid.GridAdjusted += (before, after) => OnGridAdjusted(0, before, after);
        _decks.Deck2.Beatgrid.GridAdjusted += (before, after) => OnGridAdjusted(1, before, after);
    }

    private void OnGridAdjusted(int deck, Beatgrid before, Beatgrid after)
    {
        var store = _store;
        if (store is null) return;
        var trackId = TrackIdOf(deck);
        if (trackId == Guid.Empty) return;   // not in the library: nothing is saved for it
        var remap = _writes.Enqueue(() => store.RemapAsync(trackId,
            sec => _mapping.Map(sec, before, after),
            (start, end) => _mapping.MapEnd(start, end, before, after)));
        _work = FollowAsync(_work, remap, deck, trackId);
    }

    private async Task FollowAsync(Task previous, Task remap, int deck, Guid trackId)
    {
        await previous;   // never faults: every link catches
        try
        {
            await remap;
            await _reload.ReloadAsync(deck, () => TrackIdOf(deck) == trackId);
        }
        catch (Exception ex)
        {
            _log.Error($"deck {deck + 1}: moving saved positions with the grid failed: {ex.Message}");
        }
    }

    private Guid TrackIdOf(int deck) => _library.LoadedTrackId(_decks.DeckFor(deck));
}
