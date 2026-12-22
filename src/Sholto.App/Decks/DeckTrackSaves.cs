using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

public sealed class DeckTrackSaves(IDecks decks, ILibrarySession library, IAppThread appThread, IMarkerWriteQueue writes, ILog log) : IDeckTrackSaves
{
    private readonly IDecks _decks = decks;
    private readonly ILibrarySession _library = library;
    private readonly IAppThread _appThread = appThread;
    private readonly IMarkerWriteQueue _writes = writes;
    private readonly ILog _log = log;

    public Guid TrackIdOf(int deck) => _library.LoadedTrackId(_decks.DeckFor(deck));

    public void Persist(string op, Func<Task> write) => _ = PersistAsync(op, _writes.Enqueue(write));

    public async Task LoadAsync<T>(int deck, Func<Guid, Task<T>> read, Action<T> apply)
    {
        try
        {
            var trackId = TrackIdOf(deck);
            if (trackId == Guid.Empty) return;
            await _writes.Pending;   // a save made just before this load must be read back
            var saved = await read(trackId);
            await _appThread.InvokeAsync(() =>
            {
                // Another track may have started loading while the store answered.
                if (TrackIdOf(deck) != trackId) return;
                apply(saved);
            });
        }
        catch (Exception ex)
        {
            _log.Error($"load failed: {ex.Message}");
        }
    }

    private async Task PersistAsync(string op, Task write)
    {
        try
        {
            await write;
        }
        catch (Exception ex)
        {
            _log.Error($"{op} failed: {ex.Message}");
        }
    }
}
