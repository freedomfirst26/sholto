using Microsoft.Extensions.Options;
using Sholto.App.Library.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IDeckCuePoint"/>. The cue point and the CUE light are re-derived on every frame tick, so
/// a track that loads, a grid that arrives late or a jog that moves the playhead all show without extra wiring.</summary>
public sealed class DeckCuePoint : IDeckCuePoint, IFrameTickHandler
{
    private const int ClockOrder = 50;   // the App core acts before the interfaces (100+)

    private readonly IDecks _decks;
    private readonly IDeckTrackSaves _saves;
    private readonly IEventPublisher _publisher;
    private readonly CuePointOptions _options;
    private readonly double?[] _saved = new double?[IDecks.Count];
    private readonly bool[] _loaded = new bool[IDecks.Count];
    private readonly bool[] _held = new bool[IDecks.Count];
    private readonly double?[] _publishedPosition = new double?[IDecks.Count];
    private readonly bool[] _publishedLight = new bool[IDecks.Count];
    private ICuePointStore? _store;

    public DeckCuePoint(
        IDecks decks, IDeckTrackSaves saves, IEventPublisher publisher,
        IFrameClock clock, IOptions<CuePointOptions> options)
    {
        _decks = decks;
        _saves = saves;
        _publisher = publisher;
        _options = options.Value;
        _decks.Deck1.LoadStateChanged += s => OnLoadState(0, s);
        _decks.Deck2.LoadStateChanged += s => OnLoadState(1, s);
        clock.Subscribe(this, ClockOrder);
    }

    public void Attach(ICuePointStore store)
    {
        _store = store;
        if (_decks.Deck1.LoadState == DeckLoadState.Loaded) OnLoadState(0, DeckLoadState.Loaded);
        if (_decks.Deck2.LoadState == DeckLoadState.Loaded) OnLoadState(1, DeckLoadState.Loaded);
    }

    public void Press(int deck, bool pressed)
    {
        if ((uint)deck >= IDecks.Count) return;
        var session = _decks.DeckFor(deck);
        if (!pressed)
        {
            Release(deck, session);
            return;
        }
        if (_held[deck]) return;   // some firmwares retransmit NoteOn
        _held[deck] = true;
        if (!session.IsLoaded || (_store is not null && !_loaded[deck])) return;

        double cue = CuePositionOf(session);
        if (session.IsPlaying)
        {
            // A brake still turning is ended here: it would otherwise stop the deck again under the next press.
            if (session.IsStopping) session.EndScratch(keepPlaying: false);
            if (session.IsPlaying) session.TogglePlay();
            session.Preview.End();   // a hot cue held meanwhile has nothing left to stop
            session.Transport.SeekRelative(cue - session.PlaybackSeconds);
        }
        else if (Math.Abs(session.PlaybackSeconds - cue) <= _options.AtCueToleranceSec || IsFreshAtStart(deck, session))
        {
            // A fresh track sits at 0 while its default cue is the first downbeat: preview from the cue, not set a new one.
            if (Math.Abs(session.PlaybackSeconds - cue) > _options.AtCueToleranceSec)
                session.Transport.SeekRelative(cue - session.PlaybackSeconds);
            session.TogglePlay();
            if (session.IsPlaying) session.Preview.TakeForCue();   // refused (not playable yet): no preview
        }
        else
        {
            SetCue(deck, session);
        }
        Refresh(deck, session);
    }

    public Task ReloadAsync(int deck) => (uint)deck < IDecks.Count ? LoadForDeckAsync(deck) : Task.CompletedTask;

    public void OnFrame(DateTime now)
    {
        for (var deck = 0; deck < IDecks.Count; deck++) Refresh(deck, _decks.DeckFor(deck), now);
    }

    private void Release(int deck, IDeckSession session)
    {
        _held[deck] = false;
        if (!session.Preview.IsCue) return;   // nothing previewed, or PLAY or a hot cue took the deck over
        session.Preview.End();
        if (session.IsPlaying) session.TogglePlay();
        session.Transport.SeekRelative(CuePositionOf(session) - session.PlaybackSeconds);
        Refresh(deck, session);
    }

    /// <summary>A track with no saved cue point whose playhead is still at the very start: it has never been cued or played.</summary>
    private bool IsFreshAtStart(int deck, IDeckSession session) =>
        _saved[deck] is null && session.PlaybackSeconds <= _options.AtCueToleranceSec;

    private void SetCue(int deck, IDeckSession session)
    {
        double position = PositionToSave(session);
        _saved[deck] = position;
        var store = _store;
        var trackId = _saves.TrackIdOf(deck);
        if (store is null || trackId == Guid.Empty) return;
        _saves.Persist("save", () => store.SetAsync(trackId, position));
    }

    private double PositionToSave(IDeckSession session)
    {
        double playhead = session.PlaybackSeconds;
        var grid = session.SectionGrid;
        if (!_options.SnapToBeat || grid.IsEmpty) return playhead;
        return Math.Max(0, grid.BeatAt(grid.NearestBeatIndex(playhead)));
    }

    /// <summary>The saved cue point, else the first downbeat, else the start of the track.</summary>
    private double CuePositionOf(IDeckSession session)
    {
        int deck = session.Index;
        if (_saved[deck] is { } saved) return saved;
        var grid = session.SectionGrid;
        return grid.IsEmpty ? 0 : Math.Max(0, grid.FirstDownbeatSec);
    }

    private void Refresh(int deck, IDeckSession session) => Refresh(deck, session, DateTime.UtcNow);

    private void Refresh(int deck, IDeckSession session, DateTime now)
    {
        double? position = session.IsLoaded ? CuePositionOf(session) : null;
        if (position != _publishedPosition[deck])
        {
            _publishedPosition[deck] = position;
            _publisher.Publish(new DeckCuePointChanged(deck, position));
        }
        bool light = LightOn(deck, session, position, now);
        if (light != _publishedLight[deck])
        {
            _publishedLight[deck] = light;
            _publisher.Publish(new DeckCueLightChanged(deck, light));
        }
    }

    /// <summary>Off with no track or while playing; lit while previewing or paused on the cue point; blinking while
    /// paused anywhere else.</summary>
    private bool LightOn(int deck, IDeckSession session, double? cue, DateTime now)
    {
        if (cue is not { } c) return false;
        if (session.Preview.IsCue) return true;
        if (session.IsPlaying) return false;
        if (Math.Abs(session.PlaybackSeconds - c) <= _options.AtCueToleranceSec) return true;
        long halfPeriods = (long)(now.Ticks / (_options.BlinkHalfPeriodMs * TimeSpan.TicksPerMillisecond));
        return (halfPeriods & 1L) == 0;
    }

    private void OnLoadState(int deck, DeckLoadState state)
    {
        if (state is DeckLoadState.Loading or DeckLoadState.Idle or DeckLoadState.Failed)
        {
            _loaded[deck] = false;
            _saved[deck] = null;
            return;
        }
        if (state != DeckLoadState.Loaded) return;
        _loaded[deck] = false;
        _saved[deck] = null;
        _ = LoadForDeckAsync(deck);
    }

    private Task LoadForDeckAsync(int deck) => _store is { } store
        ? _saves.LoadAsync(deck, store.GetAsync, saved =>
        {
            _saved[deck] = saved;
            _loaded[deck] = true;
        })
        : Task.CompletedTask;
}
