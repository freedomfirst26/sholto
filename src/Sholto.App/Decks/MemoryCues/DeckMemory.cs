using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Library.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Timing;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>See <see cref="IDeckMemory"/>. Follows <see cref="DeckHotCues"/>: the list is read when a track finishes
/// loading and cleared when one starts, every store answer is checked against the track still loaded, and writes are
/// queued in the order they were made. A new point shows at once under a provisional (negative) id; the store's id
/// replaces it when the write returns, and a later edit of the provisional id reaches the store under the real one.</summary>
public sealed class DeckMemory : IDeckMemory
{
    // Two loop edges this close are the same edge.
    private const double SameEdgeSec = 1e-3;
    // A start or end moved by less than this was not moved (it is not snapped again).
    private const double UnmovedSec = 1e-9;

    private readonly IDecks _decks;
    private readonly IDeckTrackSaves _saves;
    private readonly IAppThread _appThread;
    private readonly IEventPublisher _publisher;
    private readonly IBeatSnap _snap;
    private readonly ISavedLoopBeats _beats;
    private readonly MemoryCueOptions _options;
    private readonly ILog _log;
    private readonly List<MemoryPoint>[] _points = [[], []];
    private readonly bool[] _loaded = new bool[IDecks.Count];
    private readonly int?[] _lastCalled = new int?[IDecks.Count];
    // Provisional id → the store's id; written and read only inside the write queue, one link at a time.
    private readonly Dictionary<int, int> _storeIds = [];
    private int _nextProvisionalId = -1;
    private IMemoryPointStore? _store;

    public DeckMemory(
        IDecks decks, IDeckTrackSaves saves, IAppThread appThread, IEventPublisher publisher, IBeatSnap snap,
        ISavedLoopBeats beats, IOptions<MemoryCueOptions> options, ILog log)
    {
        _decks = decks;
        _saves = saves;
        _appThread = appThread;
        _publisher = publisher;
        _snap = snap;
        _beats = beats;
        _options = options.Value;
        _log = log;
        _publisher.Publish(new DeckMemoryChanged(0, []));
        _publisher.Publish(new DeckMemoryChanged(1, []));
    }

    public void Attach(IMemoryPointStore store)
    {
        _store = store;
        _decks.Deck1.LoadStateChanged += s => OnLoadState(0, s);
        _decks.Deck2.LoadStateChanged += s => OnLoadState(1, s);
        // A deck already loaded has no Loaded event coming: read its points now.
        if (_decks.Deck1.LoadState == DeckLoadState.Loaded) OnLoadState(0, DeckLoadState.Loaded);
        if (_decks.Deck2.LoadState == DeckLoadState.Loaded) OnLoadState(1, DeckLoadState.Loaded);
    }

    public IReadOnlyList<MemoryPoint> PointsOf(int deck) => (uint)deck < IDecks.Count ? _points[deck] : [];

    public void Save(int deck)
    {
        var store = _store;
        if (store is null || (uint)deck >= IDecks.Count || !_loaded[deck]) return;
        var session = _decks.DeckFor(deck);
        if (!session.IsLoaded) return;
        var trackId = _saves.TrackIdOf(deck);
        if (trackId == Guid.Empty) return;

        var looping = session.Looping;
        double start;
        double? end;
        CueColour colour;
        if (looping.ActiveLoopStartSec() is { } loopStart && looping.ActiveLoopEndSec() is { } loopEnd)
        {
            if (_points[deck].Exists(p => SameLoop(p, loopStart, loopEnd))) return;
            (start, end, colour) = (loopStart, loopEnd, _options.DefaultLoopColour);
        }
        else
        {
            start = Snapped(session, session.PlaybackSeconds);
            if (_points[deck].Exists(p => !p.IsLoop && Math.Abs(p.StartSec - start) <= _options.CallToleranceSec)) return;
            (end, colour) = (null, _options.DefaultCueColour);
        }

        var provisional = new MemoryPoint(_nextProvisionalId--, start, end, colour, null, false);
        _points[deck].Add(provisional);
        Sort(deck);
        Publish(deck);
        _publisher.Publish(new MarkerAdded(deck, start, end is not null));
        MirrorToOtherDeck(deck, trackId);
        _saves.Persist("save", async () =>
        {
            var saved = await store.AddAsync(trackId, start, end, colour);
            _storeIds[provisional.Id] = saved.Id;
            _appThread.Post(() => Confirm(deck, trackId, provisional.Id, saved.Id));
        });
    }

    public void Call(int deck, CallDirection direction)
    {
        if ((uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        if (!session.IsLoaded) return;
        var playhead = session.PlaybackSeconds;
        var points = _points[deck];
        MemoryPoint? target = null;
        if (direction == CallDirection.Next)
        {
            foreach (var p in points)
                if (p.StartSec > playhead + _options.CallToleranceSec) { target = p; break; }
        }
        else
        {
            for (var i = points.Count - 1; i >= 0; i--)
                if (points[i].StartSec < playhead - _options.CallToleranceSec) { target = points[i]; break; }
        }
        if (target is { } point) CallPoint(deck, session, point);
    }

    public void CallPoint(int deck, int id)
    {
        if ((uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        if (!session.IsLoaded) return;
        var index = IndexOf(deck, id);
        if (index >= 0) CallPoint(deck, session, _points[deck][index]);
    }

    public void DeleteCalled(int deck)
    {
        if ((uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        if (!session.IsLoaded) return;
        var points = _points[deck];
        var looping = session.Looping;
        if (looping.ActiveLoopStartSec() is { } start && looping.ActiveLoopEndSec() is { } end)
        {
            var running = points.FindIndex(p => SameLoop(p, start, end));
            if (running >= 0)
            {
                Delete(deck, points[running].Id);
                return;
            }
        }
        if (_lastCalled[deck] is { } called && IndexOf(deck, called) >= 0)
        {
            Delete(deck, called);
            return;
        }
        var playhead = session.PlaybackSeconds;
        MemoryPoint? nearest = null;
        foreach (var p in points)
        {
            var distance = Math.Abs(p.StartSec - playhead);
            if (distance > _options.CallToleranceSec) continue;
            if (nearest is not { } n || distance < Math.Abs(n.StartSec - playhead)) nearest = p;
        }
        if (nearest is { } here) Delete(deck, here.Id);
    }

    public void Update(int deck, MemoryPoint point)
    {
        var store = _store;
        if (store is null || (uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        var trackId = _saves.TrackIdOf(deck);
        if (trackId == Guid.Empty) return;
        var points = _points[deck];
        var index = IndexOf(deck, point.Id);
        if (index < 0) return;
        var before = points[index];

        var start = Math.Abs(point.StartSec - before.StartSec) > UnmovedSec ? Snapped(session, point.StartSec) : point.StartSec;
        double? end = point.EndSec;
        if (end is { } e && (before.EndSec is not { } oldEnd || Math.Abs(e - oldEnd) > UnmovedSec)) end = Snapped(session, e);
        if (end is { } last && last <= start)
        {
            _log.Write(LogLevel.Info, $"deck {deck + 1}: memory point {point.Id} moved to end at or before its start — refused");
            return;
        }
        var after = point with { StartSec = start, EndSec = end, IsActiveLoop = point.IsActiveLoop && end is not null };

        if (after.IsActiveLoop)
            for (var i = 0; i < points.Count; i++)
                if (i != index && points[i].IsActiveLoop) points[i] = points[i] with { IsActiveLoop = false };
        points[index] = after;
        Sort(deck);
        Publish(deck);
        _saves.Persist("update", () => store.UpdateAsync(trackId, after with { Id = StoreIdOf(after.Id) }));
        MirrorToOtherDeck(deck, trackId);
    }

    public void Delete(int deck, int id)
    {
        var store = _store;
        if (store is null || (uint)deck >= IDecks.Count) return;
        var index = IndexOf(deck, id);
        if (index < 0) return;
        var trackId = _saves.TrackIdOf(deck);
        _points[deck].RemoveAt(index);
        if (_lastCalled[deck] == id) _lastCalled[deck] = null;
        Publish(deck);
        if (trackId != Guid.Empty) _saves.Persist("delete", () => store.DeleteAsync(trackId, StoreIdOf(id)));
        MirrorToOtherDeck(deck, trackId);
    }

    /// <summary>The other deck holds the same track: it takes this deck's points, so neither list goes stale.</summary>
    private void MirrorToOtherDeck(int deck, Guid trackId)
    {
        if (trackId == Guid.Empty) return;
        var other = 1 - deck;
        if (!_loaded[other] || _saves.TrackIdOf(other) != trackId) return;
        _points[other].Clear();
        _points[other].AddRange(_points[deck]);
        if (_lastCalled[other] is { } called && IndexOf(other, called) < 0) _lastCalled[other] = null;
        Publish(other);
    }

    public Task ReloadAsync(int deck) => (uint)deck < IDecks.Count ? LoadForDeckAsync(deck) : Task.CompletedTask;

    private void CallPoint(int deck, IDeckSession session, MemoryPoint point)
    {
        if (point.EndSec is { } end)
            session.Looping.EngageLoop(point.StartSec, end, _beats.WholeBeats(session.SectionGrid, point.StartSec, end));
        session.Transport.SeekRelative(point.StartSec - session.PlaybackSeconds);
        _lastCalled[deck] = point.Id;
    }

    private void OnLoadState(int deck, DeckLoadState state)
    {
        if (state is DeckLoadState.Loading or DeckLoadState.Idle or DeckLoadState.Failed)
        {
            Clear(deck);
            return;
        }
        if (state != DeckLoadState.Loaded) return;
        _loaded[deck] = false;
        _ = LoadForDeckAsync(deck);
    }

    private void Clear(int deck)
    {
        _loaded[deck] = false;
        _lastCalled[deck] = null;
        if (_points[deck].Count == 0) return;
        _points[deck].Clear();
        Publish(deck);
    }

    private Task LoadForDeckAsync(int deck) => _store is { } store
        ? _saves.LoadAsync(deck, store.ListAsync, saved => Show(deck, saved))
        : Task.CompletedTask;

    private void Show(int deck, IReadOnlyList<MemoryPoint> saved)
    {
        _points[deck].Clear();
        _points[deck].AddRange(saved);
        Sort(deck);
        if (_lastCalled[deck] is { } called && IndexOf(deck, called) < 0) _lastCalled[deck] = null;
        _loaded[deck] = true;
        Publish(deck);
    }

    /// <summary>The store answered a save: the point (if still shown, on the same track) takes the store's id.</summary>
    private void Confirm(int deck, Guid trackId, int provisionalId, int storeId)
    {
        for (var d = 0; d < IDecks.Count; d++)
        {
            if (_saves.TrackIdOf(d) != trackId) continue;
            var index = IndexOf(d, provisionalId);
            if (index < 0) continue;
            _points[d][index] = _points[d][index] with { Id = storeId };
            if (_lastCalled[d] == provisionalId) _lastCalled[d] = storeId;
            Publish(d);
        }
    }

    /// <summary>The id the store knows a point by. Called inside the write queue, after any earlier save returned.</summary>
    private int StoreIdOf(int id) => id < 0 && _storeIds.TryGetValue(id, out var stored) ? stored : id;

    private double Snapped(IDeckSession session, double sec)
    {
        var grid = session.SectionGrid;
        if (!_options.SnapToBeat || grid.IsEmpty) return sec;
        return Math.Max(0, _snap.Nearest(grid, sec));
    }

    private bool SameLoop(MemoryPoint point, double start, double end) =>
        point.EndSec is { } pointEnd && Math.Abs(point.StartSec - start) <= SameEdgeSec && Math.Abs(pointEnd - end) <= SameEdgeSec;

    private int IndexOf(int deck, int id) => _points[deck].FindIndex(p => p.Id == id);

    private void Sort(int deck) => _points[deck].Sort((a, b) => a.StartSec != b.StartSec ? a.StartSec.CompareTo(b.StartSec) : a.Id.CompareTo(b.Id));

    private void Publish(int deck)
    {
        var points = _points[deck].ToArray();
        _publisher.Publish(new DeckMemoryChanged(deck, points));
        var cues = new List<double>(points.Length);
        foreach (var p in points)
            if (!p.IsLoop) cues.Add(p.StartSec);
        _decks.DeckFor(deck).SetMarkers(cues);
    }
}
