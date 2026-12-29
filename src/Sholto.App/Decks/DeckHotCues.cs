using Microsoft.Extensions.Options;
using Sholto.App.Library.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IDeckHotCues"/>.</summary>
public sealed class DeckHotCues(
    IDecks decks, IDeckTrackSaves saves, IEventPublisher publisher, IOptions<HotCueOptions> options) : IDeckHotCues
{
    private const int PadCount = 8;

    private readonly IDecks _decks = decks;
    private readonly IDeckTrackSaves _saves = saves;
    private readonly IEventPublisher _publisher = publisher;
    private readonly HotCueOptions _options = options.Value;
    private readonly HotCue?[][] _cues = [new HotCue?[PadCount], new HotCue?[PadCount]];
    private readonly bool[] _cuesLoaded = new bool[IDecks.Count];
    private readonly double[] _previewSec = new double[IDecks.Count];
    private IHotCueStore? _store;

    public void Attach(IHotCueStore store)
    {
        _store = store;
        _decks.Deck1.LoadStateChanged += s => OnLoadState(0, s);
        _decks.Deck2.LoadStateChanged += s => OnLoadState(1, s);
        // A deck already loaded has no Loaded event coming: read its cues now, or its pads stay locked.
        if (_decks.Deck1.LoadState == DeckLoadState.Loaded) OnLoadState(0, DeckLoadState.Loaded);
        if (_decks.Deck2.LoadState == DeckLoadState.Loaded) OnLoadState(1, DeckLoadState.Loaded);
    }

    public void Press(int deck, int pad, bool pressed)
    {
        if (_store is null || (uint)pad >= PadCount) return;
        var session = _decks.DeckFor(deck);
        if (!pressed)
        {
            Release(deck, pad, session);
            return;
        }
        if (!session.IsLoaded || !_cuesLoaded[deck]) return;
        if (_cues[deck][pad] is { } cue) Jump(deck, pad, cue, session);
        else Set(deck, pad, session);
    }

    public void Delete(int deck, int pad)
    {
        var store = _store;
        if (store is null || (uint)pad >= PadCount || _cues[deck][pad] is null) return;
        var trackId = _saves.TrackIdOf(deck);
        _cues[deck][pad] = null;
        Publish(deck);
        if (trackId != Guid.Empty) _saves.Persist("delete", () => store.DeleteAsync(trackId, pad));
        MirrorToOtherDeck(deck, trackId);
    }

    public void SetAtPlayhead(int deck, int pad)
    {
        if (_store is null || (uint)pad >= PadCount || (uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        if (!session.IsLoaded || !_cuesLoaded[deck] || _cues[deck][pad] is not null) return;
        Set(deck, pad, session);
    }

    public void SetMode(int deck, int pad, HotCueTriggerMode mode)
    {
        var store = _store;
        if (store is null || (uint)pad >= PadCount || (uint)deck >= IDecks.Count || _cues[deck][pad] is not { } old || old.Mode == mode) return;
        var trackId = _saves.TrackIdOf(deck);
        var cue = old with { Mode = mode };
        _cues[deck][pad] = cue;
        var preview = _decks.DeckFor(deck).Preview;
        if (mode == HotCueTriggerMode.Play && preview.IsPad(pad)) preview.End();   // no held preview left to undo
        Publish(deck);
        if (trackId != Guid.Empty) _saves.Persist("mode", () => store.SetAsync(trackId, cue));
        MirrorToOtherDeck(deck, trackId);
    }

    public void Update(int deck, int pad, CueColour colour, string? name)
    {
        var store = _store;
        if (store is null || (uint)pad >= PadCount || (uint)deck >= IDecks.Count || _cues[deck][pad] is not { } old) return;
        var trackId = _saves.TrackIdOf(deck);
        var cue = old with { Colour = colour, Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim() };
        _cues[deck][pad] = cue;
        Publish(deck);
        if (trackId != Guid.Empty) _saves.Persist("update", () => store.SetAsync(trackId, cue));
        MirrorToOtherDeck(deck, trackId);
    }

    /// <summary>The other deck holds the same track: it takes this deck's cues, so neither list goes stale and an
    /// empty-looking pad there can never overwrite a saved cue.</summary>
    private void MirrorToOtherDeck(int deck, Guid trackId)
    {
        if (trackId == Guid.Empty) return;
        var other = 1 - deck;
        if (!_cuesLoaded[other] || _saves.TrackIdOf(other) != trackId) return;
        Array.Copy(_cues[deck], _cues[other], PadCount);
        Publish(other);
    }

    private void Set(int deck, int pad, IDeckSession session)
    {
        var store = _store!;
        var trackId = _saves.TrackIdOf(deck);
        if (trackId == Guid.Empty) return;
        var cue = new HotCue(pad, PositionToSave(session), _options.DefaultColour);
        _cues[deck][pad] = cue;
        Publish(deck);
        _saves.Persist("save", () => store.SetAsync(trackId, cue));
        MirrorToOtherDeck(deck, trackId);
    }

    private double PositionToSave(IDeckSession session)
    {
        double playhead = session.PlaybackSeconds;
        var grid = session.SectionGrid;
        if (!_options.SnapToBeat || grid.IsEmpty) return playhead;
        return Math.Max(0, grid.BeatAt(grid.NearestBeatIndex(playhead)));
    }

    private void Jump(int deck, int pad, HotCue cue, IDeckSession session)
    {
        // Still braking to a stop: the pad starts it again from the cue, as it does a deck that has stopped.
        bool stopping = session.IsStopping;
        if (stopping) session.EndScratch(keepPlaying: true);
        session.Transport.SeekRelative(cue.PositionSec - session.PlaybackSeconds);
        if (!session.IsPlaying)
        {
            session.TogglePlay();
            if (!session.IsPlaying) return;   // refused: not playable yet
        }
        else if (!stopping && !session.Preview.IsOn) return;   // was playing: keep playing
        // Play mode: the deck plays on, so there is no held preview for a release to undo.
        if (cue.Mode == HotCueTriggerMode.Play)
        {
            session.Preview.End();
            return;
        }
        session.Preview.TakeForPad(pad);
        _previewSec[deck] = cue.PositionSec;
    }

    public Task ReloadAsync(int deck) => (uint)deck < IDecks.Count ? LoadForDeckAsync(deck) : Task.CompletedTask;

    private void Release(int deck, int pad, IDeckSession session)
    {
        if (!session.Preview.IsPad(pad)) return;   // nothing previewed, or PLAY, CUE or another pad took the deck over
        session.Preview.End();
        if (session.IsPlaying) session.TogglePlay();
        session.Transport.SeekRelative(_previewSec[deck] - session.PlaybackSeconds);
    }

    private void OnLoadState(int deck, DeckLoadState state)
    {
        if (state is DeckLoadState.Loading or DeckLoadState.Idle or DeckLoadState.Failed)
        {
            Clear(deck);
            return;
        }
        if (state != DeckLoadState.Loaded) return;
        _cuesLoaded[deck] = false;
        _ = LoadForDeckAsync(deck);
    }

    private void Clear(int deck)
    {
        _cuesLoaded[deck] = false;
        Array.Clear(_cues[deck]);
        Publish(deck);
    }

    private Task LoadForDeckAsync(int deck) => _store is { } store
        ? _saves.LoadAsync(deck, store.ListAsync, saved => Show(deck, saved))
        : Task.CompletedTask;

    private void Show(int deck, IReadOnlyList<HotCue> saved)
    {
        Array.Clear(_cues[deck]);
        foreach (var cue in saved)
            if ((uint)cue.Pad < PadCount) _cues[deck][cue.Pad] = cue;
        _cuesLoaded[deck] = true;
        Publish(deck);
    }

    private void Publish(int deck)
    {
        var list = new List<HotCue>(PadCount);
        foreach (var cue in _cues[deck])
            if (cue is { } c) list.Add(c);
        _publisher.Publish(new DeckHotCuesChanged(deck, list.ToArray()));
    }
}
