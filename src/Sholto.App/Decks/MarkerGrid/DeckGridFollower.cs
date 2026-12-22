using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Browsing;
using Sholto.App.Library.Markers;
using Sholto.Data;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>See <see cref="IDeckGridFollower"/>. On a deck's <c>GridAdjusted</c>, with a catalogued track loaded: one
/// remap of the track's markers through <see cref="IMarkerGridMapping"/>, then a reload of the memory points, the hot
/// cues and the cue point, in that order. Each adjustment's work is queued behind the previous one's, so quick nudges
/// apply in the order made; failures are logged, never thrown.</summary>
public sealed class DeckGridFollower(
    IDecks decks, ILibrarySession library, IMarkerGridMapping mapping, IDeckMemory memory, IDeckHotCues hotCues,
    IDeckCuePoint cuePoint, IAppThread appThread, ILog log) : IDeckGridFollower
{
    private readonly IDecks _decks = decks;
    private readonly ILibrarySession _library = library;
    private readonly IMarkerGridMapping _mapping = mapping;
    private readonly IDeckMemory _memory = memory;
    private readonly IDeckHotCues _hotCues = hotCues;
    private readonly IDeckCuePoint _cuePoint = cuePoint;
    private readonly IAppThread _appThread = appThread;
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
        var trackId = TrackIdOf(_decks.DeckFor(deck));
        if (trackId == Guid.Empty) return;   // not in the library: nothing is saved for it
        _work = FollowAsync(_work, store, deck, trackId, before, after);
    }

    private async Task FollowAsync(Task previous, IMarkerGridStore store, int deck, Guid trackId, Beatgrid before, Beatgrid after)
    {
        await previous;   // never faults: every link catches
        try
        {
            await store.RemapAsync(trackId, sec => _mapping.Map(sec, before, after));
            await ReloadAsync(deck, trackId, () => _memory.ReloadAsync(deck));
            await ReloadAsync(deck, trackId, () => _hotCues.ReloadAsync(deck));
            await ReloadAsync(deck, trackId, () => _cuePoint.ReloadAsync(deck));
        }
        catch (Exception ex)
        {
            _log.Error($"deck {deck + 1}: moving saved positions with the grid failed: {ex.Message}");
        }
    }

    /// <summary>Starts one reload on the app thread, unless another track was loaded meanwhile (its own load reads
    /// its positions), and waits for it.</summary>
    private async Task ReloadAsync(int deck, Guid trackId, Func<Task> reload)
    {
        var running = await _appThread.InvokeAsync(() =>
            TrackIdOf(_decks.DeckFor(deck)) == trackId ? reload() : Task.CompletedTask);
        await running;
    }

    private Guid TrackIdOf(IDeckSession session) =>
        session.LoadedTrack is { } track ? _library.TrackIdFor(track.FilePath) : Guid.Empty;
}
