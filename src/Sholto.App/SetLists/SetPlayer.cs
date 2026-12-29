using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetPlayer"/>
/// <remarks>Each frame, right after the transition conductor: follow the DJ (the next song is the only one playing, so it is
/// current now); take in a finished read of the set; settle the tempo; offer the next join to the conductor; publish
/// <see cref="SetPlayChanged"/> when anything shown changed. A read of the set is picked up on the frame after it finishes, so
/// everything here stays on the app thread.
/// <para>The one way a join starts is the DJ's own queue (SHIFT + PLAY), so there is no second countdown: while a transition is
/// under way the stage and the bars are the conductor's, from <see cref="TransitionChanged"/>. An edit of the set, or STOP, never
/// touches a transition the DJ has queued.</para></remarks>
public sealed class SetPlayer(IDecks decks, IPlannedJoins joins, ICommandHandler<LoadTrackIntoDeck> loader, ISetListReader reader,
    ITempoSettle settle, IFrameClock clock, IEventPublisher publisher, ILog log) : ISetPlayer
{
    // Right after the transition conductor (5).
    private const int Order = 6;
    private const int NoDeck = -1;

    // Rounding of a play position to whole audio frames; far below one video frame.
    private const double BarReadToleranceBars = 0.001;

    private readonly IDecks _decks = decks;
    private readonly IPlannedJoins _joins = joins;
    private readonly ICommandHandler<LoadTrackIntoDeck> _loader = loader;
    private readonly ISetListReader _reader = reader;
    private readonly ITempoSettle _settle = settle;
    private readonly IFrameClock _clock = clock;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILog _log = log;
    private readonly Origin _origin = new(InterfaceIds.MainUI, "set-list", "set-list");

    // The run. No detail = off, or START is still reading the set.
    private Guid _setId;
    private SetListDetail? _detail;
    private Task<SetListDetail?>? _read;
    private StartSetList? _starting;

    // An edit that arrived while the next song was already playing; taken in once that mix is over.
    private SetListDetail? _held;

    // The song playing now (null: START found a song outside the set playing) and the one after it, on the other deck.
    private SetSong? _current, _next;
    private int _currentDeck;
    private bool _currentFailed;

    // The next song: its load failed, seen waiting there stopped.
    private bool _nextFailed, _nextSeen;

    // The phrase transition as the conductor last told it, and what it did for the next song: the line was reached, the OUT marker too.
    private TransitionChanged _transition = new(TransitionStage.Idle, NoDeck, NoDeck, 0, 0, 0, 0, 0, false, TransitionRefusal.None);
    private bool _broughtIn, _joined;
    private bool _wasUnderWay;

    // Per deck, the copy of a song this run already mixed out of.
    private readonly Track?[] _leftBehind = new Track?[IDecks.Count];

    private bool _published;
    private SetPlayChanged _last;

    private int NextDeck => 1 - _currentDeck;

    private bool UnderWay => _transition.Stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running;

    public void Start()
    {
        _clock.Subscribe(this, Order);
        PublishOff(Guid.Empty, SetPlayReason.None);
    }

    // ---- Commands and facts --------------------------------------------------------------------------------

    public void Handle(in StartSetList command)
    {
        End();
        _setId = command.SetListId;
        _starting = command;
        _read = _reader.ReadAsync(_setId);
        TakeRead();
    }

    public void Handle(in StopSetList command)
    {
        End();
        PublishOff(Guid.Empty, SetPlayReason.None);
    }

    public void Handle(in LoadNextSetSong command)
    {
        if (_detail is null || _next is null || IsMissing(_next)) return;
        if (Holds(NextDeck, _next) && !_nextFailed) return;
        if (Moves(_decks.DeckFor(NextDeck)))
        {
            Info($"{command.Origin.GestureName}: deck {NextDeck + 1} is playing, nothing loaded");
            return;
        }
        _nextFailed = false;
        Load(NextDeck, _next);
    }

    public void Handle(in TransitionChanged e)
    {
        _transition = e;
        if (!IntoNext) return;
        if (e.Stage == TransitionStage.Running) _broughtIn = true;
        if (e.Stage == TransitionStage.Done) _joined = _broughtIn;
    }

    public void Handle(in SetListsChanged e)
    {
        if (e.SetListId != _setId || (_detail is null && _starting is null)) return;
        if (e.Deleted)
        {
            StopChanged();
            return;
        }
        // A later read replaces one still on its way.
        _read = _reader.ReadAsync(_setId);
        TakeRead();
    }

    public void Handle(in TrackLoadFailed e)
    {
        if (_detail is null) return;
        if (e.Deck == NextDeck && e.FilePath == _next?.Song.FilePath) _nextFailed = true;
        else if (e.Deck == _currentDeck && e.FilePath == _current?.Song.FilePath) _currentFailed = true;
    }

    public void OnFrame(DateTime now)
    {
        Follow();
        TakeRead();
        if (_held is { } held && !NextIsMixing()) Apply(held);
        if (_detail is null) return;

        // A transition that just armed, ours or the DJ's, needs the tempo to stay where it is.
        if (UnderWay && !_wasUnderWay) _settle.Cancel();
        _wasUnderWay = UnderWay;
        _settle.OnFrame();
        Show();
    }

    // ---- Start and stop ------------------------------------------------------------------------------------

    private void Begin(SetListDetail? detail, Guid fromEntryId)
    {
        if (detail is null || detail.Songs.Count == 0)
        {
            PublishOff(_setId, SetPlayReason.SongMissing);
            return;
        }
        if (_decks.Deck1.IsPlaying && _decks.Deck2.IsPlaying)
        {
            PublishOff(_setId, SetPlayReason.DeckBusy);
            return;
        }

        int playing = _decks.Deck1.IsPlaying ? 0 : _decks.Deck2.IsPlaying ? 1 : NoDeck;
        string? playingPath = playing == NoDeck ? null : _decks.DeckFor(playing).LoadedTrack?.FilePath;
        int from = fromEntryId == Guid.Empty ? Math.Max(0, IndexOfSong(detail, playingPath)) : IndexOfEntry(detail, fromEntryId);
        if (from < 0)
        {
            PublishOff(_setId, SetPlayReason.SongMissing);
            return;
        }

        var song = detail.Songs[from];
        _detail = detail;
        // Nothing plays: the deck that holds the song already, or deck 1.
        _currentDeck = playing != NoDeck ? playing : Holds(0, song) || !Holds(1, song) ? 0 : 1;
        if (playing == NoDeck || playingPath == song.Song.FilePath)
        {
            _current = song;
            _next = SongAt(detail, from + 1);
            if (playing == NoDeck && !Holds(_currentDeck, song) && !IsMissing(song)) Load(_currentDeck, song);
        }
        else
        {
            // A song outside the set, or another of its songs, is playing: the wanted one comes in after it, by hand.
            _current = null;
            _next = song;
        }
        _wasUnderWay = UnderWay;
        Info($"started at song {from + 1} of {detail.Songs.Count}");
        Show();
    }

    /// <summary>Forget the run. Both decks are left alone, and so is a transition the DJ has queued.</summary>
    private void End()
    {
        _joins.Offer(null);
        _settle.Cancel();
        _setId = Guid.Empty;
        _detail = _held = null;
        _read = null;
        _starting = null;
        _current = _next = null;
        _currentFailed = false;
        Array.Clear(_leftBehind);
        ResetNext();
    }

    private void StopChanged()
    {
        var setId = _setId;
        Info("the set changed under the current song: stopped");
        End();
        PublishOff(setId, SetPlayReason.SetChanged);
    }

    // ---- The set as saved ----------------------------------------------------------------------------------

    private void TakeRead()
    {
        if (_read is not { IsCompleted: true } read) return;
        _read = null;
        var starting = _starting;
        _starting = null;
        if (!read.IsCompletedSuccessfully)
        {
            _log.Error($"reading the set failed: {read.Exception?.GetBaseException().Message}");
            // An edit that cannot be read leaves the run on the set it knows.
            if (starting is not null) PublishOff(_setId, SetPlayReason.LoadFailed);
            return;
        }
        if (starting is { } start) Begin(read.Result, start.FromEntryId);
        else if (read.Result is null) StopChanged();
        else if (NextIsMixing()) _held = read.Result;
        else Apply(read.Result);
    }

    /// <summary>The next song is on air with the current one (not just rolling silently towards its IN marker), so changing
    /// what comes next must wait until the DJ has settled on one of the two.</summary>
    private bool NextIsMixing() =>
        _next is not null && _nextSeen && _decks.DeckFor(NextDeck).IsPlaying && !(IntoNext && _transition.Stage == TransitionStage.PreRoll);

    private void Apply(SetListDetail detail)
    {
        _held = null;
        int at = IndexOfEntry(detail, (_current ?? _next)!.EntryId);
        if (at < 0)
        {
            StopChanged();
            return;
        }

        var current = _current is null ? null : detail.Songs[at];
        var next = _current is null ? detail.Songs[at] : SongAt(detail, at + 1);
        bool nextChanged = next?.EntryId != _next?.EntryId || next?.Song.FilePath != _next?.Song.FilePath;
        if (nextChanged) ResetNext();
        _detail = detail;
        _current = current;
        _next = next;
    }

    private SetSong? SongAt(SetListDetail detail, int index) => index < detail.Songs.Count ? detail.Songs[index] : null;

    private int IndexOfEntry(SetListDetail detail, Guid entryId)
    {
        for (int i = 0; i < detail.Songs.Count; i++)
            if (detail.Songs[i].EntryId == entryId) return i;
        return -1;
    }

    private int IndexOfSong(SetListDetail detail, string? filePath)
    {
        for (int i = 0; i < detail.Songs.Count; i++)
            if (detail.Songs[i].Song.FilePath == filePath) return i;
        return -1;
    }

    // ---- Follow the DJ -------------------------------------------------------------------------------------

    /// <summary>The next song plays and the current one does not: it is the current song now, however that came about. The next
    /// song must have been seen waiting first, or the outgoing copy of a song that comes round again would count.</summary>
    private void Follow()
    {
        if (_detail is null || _next is null || !_nextSeen || !Holds(NextDeck, _next)) return;
        var outgoing = _decks.DeckFor(_currentDeck);
        if (outgoing.IsPlaying || !_decks.DeckFor(NextDeck).IsPlaying) return;

        _leftBehind[_currentDeck] = outgoing.LoadedTrack;
        bool atMatchedTempo = _broughtIn && _decks.DeckFor(NextDeck).WasMagnetAdjusted;
        _currentDeck = NextDeck;
        _current = _next;
        _next = SongAt(_detail, IndexOfEntry(_detail, _current.EntryId) + 1);
        _currentFailed = false;
        ResetNext();
        Info($"now playing on deck {_currentDeck + 1}: {_current.Song.Title}");
        // Sholto matched this tempo, so it gives the song its own one back. A tempo the DJ chose, or mixed by hand, is the DJ's.
        if (atMatchedTempo && !UnderWay) _settle.Begin(_currentDeck);
    }

    private void ResetNext() => _nextFailed = _nextSeen = _broughtIn = _joined = false;

    // ---- What to offer, and what to show -------------------------------------------------------------------

    private void Show()
    {
        SeeNext();
        _joins.Offer(NextJoin());
        var (stage, why, barsToGo) = Judge();
        Publish(new SetPlayChanged(_setId, stage, why, _current?.EntryId ?? Guid.Empty, _currentDeck,
            _next?.EntryId ?? Guid.Empty, _next is null ? NoDeck : NextDeck, barsToGo));
    }

    /// <summary>The next song waits, stopped, on its deck: from now on hearing it alone means the DJ mixed over to it.</summary>
    private void SeeNext()
    {
        if (_next is null) return;
        if (!Holds(NextDeck, _next)) _nextSeen = false;
        else if (!_decks.DeckFor(NextDeck).IsPlaying) _nextSeen = true;
    }

    /// <summary>The join as the DJ's queue would run it: both songs on their decks and nothing wrong with the plan. Null otherwise, and
    /// then a queue goes by the phrase lines alone.</summary>
    private PlannedJoin? NextJoin() =>
        _current is { ToNext: { State: JoinState.Ready } join } && _next is not null && Holds(_currentDeck, _current) && Holds(NextDeck, _next)
            ? new PlannedJoin(NextDeck, join.FromBar, join.ToBar, join.Settings)
            : null;

    /// <summary>The transition under way or just over goes into the next song.</summary>
    private bool IntoNext => _next is not null && _transition.ToDeck == NextDeck && Holds(NextDeck, _next);

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) Judge()
    {
        if (_next is null) return (SetPlayStage.Finished, SetPlayReason.None, 0);
        if (UnderWay && IntoNext)
            return (_transition.Stage == TransitionStage.Running ? SetPlayStage.Running : SetPlayStage.Armed, SetPlayReason.None, _transition.BarsToGo);
        if (_current is not null && CurrentTrouble(_current) is { } trouble) return (trouble.Stage, trouble.Why, 0);
        if (NextTrouble(_next) is { } wait) return (wait.Stage, wait.Why, wait.Stage == SetPlayStage.LoadNext ? BarsToJoin(_current?.ToNext) : 0);
        // Both are heard, and the outgoing one still has to stop.
        if (_decks.DeckFor(NextDeck).IsPlaying) return ByHand(_joined ? SetPlayReason.None : SetPlayReason.TookOver);
        return JudgeJoin(_current?.ToNext);
    }

    /// <summary>What keeps the current song from being mixed out of, or null when nothing does.</summary>
    private (SetPlayStage Stage, SetPlayReason Why)? CurrentTrouble(SetSong current)
    {
        var deck = _decks.DeckFor(_currentDeck);
        bool holds = Holds(_currentDeck, current);
        if (holds && deck.CanPlay) return HasGrid(deck) ? null : (SetPlayStage.ByHand, SetPlayReason.NeedsAnalysis);
        if (_currentFailed) return (SetPlayStage.ByHand, SetPlayReason.LoadFailed);
        if (holds) return (SetPlayStage.Loading, SetPlayReason.None);
        // The DJ put something else on this deck.
        return (SetPlayStage.ByHand, IsMissing(current) ? SetPlayReason.SongMissing : SetPlayReason.TookOver);
    }

    /// <summary>What the next song waits for; null when it is on its deck and has a grid.</summary>
    private (SetPlayStage Stage, SetPlayReason Why)? NextTrouble(SetSong next)
    {
        var deck = _decks.DeckFor(NextDeck);
        if (!Holds(NextDeck, next))
        {
            if (IsMissing(next)) return (SetPlayStage.ByHand, SetPlayReason.SongMissing);
            return (SetPlayStage.LoadNext, _nextFailed ? SetPlayReason.LoadFailed : Moves(deck) ? SetPlayReason.DeckBusy : SetPlayReason.None);
        }
        if (deck.CanPlay)
        {
            _nextFailed = false;
            return HasGrid(deck) ? null : (SetPlayStage.ByHand, SetPlayReason.NeedsAnalysis);
        }
        return _nextFailed ? (SetPlayStage.LoadNext, SetPlayReason.LoadFailed) : (SetPlayStage.Loading, SetPlayReason.None);
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) JudgeJoin(SetJoin? join)
    {
        if (join is null) return ByHand(SetPlayReason.Unplanned);
        if (join.State != JoinState.Ready) return ByHand(WhyNot(join.State));
        double toGo = join.FromBar - Bar(_currentDeck);
        return toGo <= BarReadToleranceBars ? ByHand(SetPlayReason.JoinPassed) : (SetPlayStage.Planned, SetPlayReason.None, WholeBars(toGo));
    }

    /// <summary>The bars the DJ has left to load the next song before the planned join; 0 when there is none to be in time for.</summary>
    private int BarsToJoin(SetJoin? join) =>
        join is { State: JoinState.Ready } && _decks.DeckFor(_currentDeck).SectionGrid.BarPeriodSec > 0 ? WholeBars(join.FromBar - Bar(_currentDeck)) : 0;

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) ByHand(SetPlayReason why) => (SetPlayStage.ByHand, why, 0);

    /// <summary>A join past the end or running into the one before it needs the DJ's eye, like one whose grid moved.</summary>
    private SetPlayReason WhyNot(JoinState state) => state switch
    {
        JoinState.SongMissing => SetPlayReason.SongMissing,
        JoinState.NeedsAnalysis => SetPlayReason.NeedsAnalysis,
        JoinState.Unplanned => SetPlayReason.Unplanned,
        JoinState.TempoTooFar => SetPlayReason.TempoTooFar,
        _ => SetPlayReason.NeedsCheck,
    };

    // ---- Decks ---------------------------------------------------------------------------------------------

    private void Load(int deck, SetSong song)
    {
        Info($"loading into deck {deck + 1}: {song.Song.Title}");
        // A song that comes round again can find the copy it was mixed out of still on this deck: that one is played out, so
        // it is loaded afresh. The loader would otherwise leave a deck that holds the track as it is.
        _loader.Handle(new LoadTrackIntoDeck(deck, song.Song.FilePath, ReplacePlaying: false, _origin, Reload: true));
    }

    private bool Holds(int deck, SetSong song) =>
        _decks.DeckFor(deck).LoadedTrack is { } track && track.FilePath == song.Song.FilePath && !ReferenceEquals(track, _leftBehind[deck]);

    /// <summary>Playing, or held under the platter (a paused deck runs while it is scratched).</summary>
    private bool Moves(IDeckSession deck) => deck.IsPlaying || deck.Loading.IsPlaying;

    private bool HasGrid(IDeckSession deck) => deck.SectionGrid.BarPeriodSec > 0;

    private bool IsMissing(SetSong song) => song.Song.State is SongProfileState.FileMissing or SongProfileState.Unknown;

    private double Bar(int deck)
    {
        var session = _decks.DeckFor(deck);
        var grid = session.SectionGrid;
        return (session.PlaybackSeconds - grid.FirstDownbeatSec) / grid.BarPeriodSec;
    }

    private int WholeBars(double bars) => Math.Max(0, (int)Math.Ceiling(bars - BarReadToleranceBars));

    // ---- Publishing ----------------------------------------------------------------------------------------

    private void PublishOff(Guid setId, SetPlayReason why) =>
        Publish(new SetPlayChanged(setId, SetPlayStage.Off, why, Guid.Empty, NoDeck, Guid.Empty, NoDeck, 0));

    private void Publish(in SetPlayChanged e)
    {
        if (_published && e == _last) return;
        _published = true;
        _last = e;
        _publisher.Publish(e);
    }

    private void Info(string message) => _log.Info(message);
}
