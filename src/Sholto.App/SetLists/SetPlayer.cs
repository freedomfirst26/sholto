using Microsoft.Extensions.Options;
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
/// current now); take in a finished read of the set; settle the tempo; load the next song when its deck is free; arm the join
/// when it is near; publish <see cref="SetPlayChanged"/> when anything shown changed. A read of the set is picked up on the
/// frame after it finishes, so everything here stays on the app thread.</remarks>
public sealed class SetPlayer(IDecks decks, IPlannedTransitions transitions, ICommandHandler<LoadTrackIntoDeck> loader, ISetListReader reader,
    ITempoSettle settle, IFrameClock clock, IEventPublisher publisher, IOptions<SetListOptions> options, ILog log) : ISetPlayer
{
    // Right after the transition conductor (5).
    private const int Order = 6;
    private const int NoDeck = -1;

    // Rounding of a play position to whole audio frames; far below one video frame.
    private const double BarReadToleranceBars = 0.001;

    private readonly IDecks _decks = decks;
    private readonly IPlannedTransitions _transitions = transitions;
    private readonly ICommandHandler<LoadTrackIntoDeck> _loader = loader;
    private readonly ISetListReader _reader = reader;
    private readonly ITempoSettle _settle = settle;
    private readonly IFrameClock _clock = clock;
    private readonly IEventPublisher _publisher = publisher;
    private readonly SetListOptions _options = options.Value;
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

    // The next song: sent to its deck once, its load failed, seen waiting there stopped.
    private bool _nextSent, _nextFailed, _nextSeen;
    private bool _afterJoin;

    // The join: under way because we armed it, or used up for this approach and why.
    private bool _ours, _joinSpent;
    private SetPlayReason _spentWhy;
    private bool _wasUnderWay;

    // Songs this run has played or loaded, which it may replace; per deck, the copy it already mixed out of.
    private readonly HashSet<string> _runSongs = new(StringComparer.Ordinal);
    private readonly Track?[] _leftBehind = new Track?[IDecks.Count];
    private readonly DateTime?[] _stoppedAt = new DateTime?[IDecks.Count];

    private bool _published;
    private SetPlayChanged _last;

    private int NextDeck => 1 - _currentDeck;

    private bool UnderWay => _transitions.Stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running;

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
        NoteStops(now);
        Follow();
        TakeRead();
        if (_held is { } held && !NextIsMixing()) Apply(held);
        if (_detail is null) return;

        // A transition that just armed, ours or the DJ's, needs the tempo to stay where it is.
        if (UnderWay && !_wasUnderWay) _settle.Cancel();
        _wasUnderWay = UnderWay;
        _settle.OnFrame();
        Show(now, justStarted: false);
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
        _currentDeck = Math.Max(0, playing);
        if (playing == NoDeck || playingPath == song.Song.FilePath)
        {
            _current = song;
            _next = SongAt(detail, from + 1);
            _runSongs.Add(song.Song.FilePath);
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
        Show(_clock.Now, justStarted: true);
    }

    /// <summary>Forget the run. An armed join is dropped; a join already running and both decks are left alone.</summary>
    private void End()
    {
        CancelOurs();
        _settle.Cancel();
        _setId = Guid.Empty;
        _detail = _held = null;
        _read = null;
        _starting = null;
        _current = _next = null;
        _currentFailed = _afterJoin = false;
        _runSongs.Clear();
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

    /// <summary>The next song is on air with the current one (not just rolling silently towards an armed join), so changing
    /// what comes next must wait until the DJ has settled on one of the two.</summary>
    private bool NextIsMixing() =>
        _next is not null && _nextSeen && _decks.DeckFor(NextDeck).IsPlaying && !(_ours && _transitions.Stage == TransitionStage.PreRoll);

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
        bool joinChanged = nextChanged || !SamePlan(_current?.ToNext, current?.ToNext);
        if (joinChanged) CancelOurs();
        if (nextChanged) ResetNext();
        else if (joinChanged) ResetJoin();
        _detail = detail;
        _current = current;
        _next = next;
    }

    private bool SamePlan(SetJoin? a, SetJoin? b) =>
        a?.State == b?.State && a?.FromBar == b?.FromBar && a?.ToBar == b?.ToBar && a?.LengthBars == b?.LengthBars && a?.Style == b?.Style;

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

    private void NoteStops(DateTime now)
    {
        for (int deck = 0; deck < IDecks.Count; deck++)
            _stoppedAt[deck] = Moves(_decks.DeckFor(deck)) ? null : _stoppedAt[deck] ?? now;
    }

    /// <summary>The next song plays and the current one does not: it is the current song now, however that came about. The next
    /// song must have been seen waiting first, or the outgoing copy of a song that comes round again would count.</summary>
    private void Follow()
    {
        if (_detail is null || _next is null || !_nextSeen || !Holds(NextDeck, _next)) return;
        var outgoing = _decks.DeckFor(_currentDeck);
        if (outgoing.IsPlaying || !_decks.DeckFor(NextDeck).IsPlaying) return;

        _leftBehind[_currentDeck] = outgoing.LoadedTrack;
        if (outgoing.LoadedTrack is { } left && _current is null) _runSongs.Add(left.FilePath);
        _currentDeck = NextDeck;
        _current = _next;
        _next = SongAt(_detail, IndexOfEntry(_detail, _current.EntryId) + 1);
        _currentFailed = false;
        _ours = false;
        _afterJoin = true;
        ResetNext();
        Info($"now playing on deck {_currentDeck + 1}: {_current.Song.Title}");
        _settle.Begin(_currentDeck);
    }

    private void ResetNext()
    {
        _nextSent = _nextFailed = _nextSeen = false;
        ResetJoin();
    }

    private void ResetJoin()
    {
        _joinSpent = false;
        _spentWhy = SetPlayReason.None;
    }

    // ---- Load, arm, and what to show -----------------------------------------------------------------------

    private void Show(DateTime now, bool justStarted)
    {
        var (stage, why, barsToGo) = Judge(now, justStarted);
        Publish(new SetPlayChanged(_setId, stage, why, _current?.EntryId ?? Guid.Empty, _currentDeck,
            _next?.EntryId ?? Guid.Empty, _next is null ? NoDeck : NextDeck, barsToGo));
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) Judge(DateTime now, bool justStarted)
    {
        if (_next is null) return (SetPlayStage.Finished, SetPlayReason.None, 0);
        if (_ours) ReadOurs();
        // The next song loads whatever else is wrong, so a mix by hand has it too.
        var waiting = PrepareNext(_next, now, justStarted);
        if (_ours) return Mirror();
        if (_current is not null && CurrentTrouble(_current) is { } trouble) return (trouble.Stage, trouble.Why, 0);
        if (_joinSpent && _spentWhy == SetPlayReason.TookOver) return ByHand(SetPlayReason.TookOver);
        if (waiting is { } wait) return (wait.Stage, wait.Why, 0);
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

    /// <summary>Get the next song onto its deck. Null when it is there and has a grid, otherwise what it waits for.</summary>
    private (SetPlayStage Stage, SetPlayReason Why)? PrepareNext(SetSong next, DateTime now, bool justStarted)
    {
        var deck = _decks.DeckFor(NextDeck);
        if (!Holds(NextDeck, next))
        {
            _nextSeen = false;
            if (_nextFailed) return (SetPlayStage.ByHand, SetPlayReason.LoadFailed);
            if (IsMissing(next)) return (SetPlayStage.ByHand, SetPlayReason.SongMissing);
            // Sent once and gone again means the DJ replaced it or took the load back: leave that alone.
            if (_nextSent || Moves(deck) || !(justStarted || IsFree(deck))) return (SetPlayStage.Loading, SetPlayReason.DeckBusy);
            if (_afterJoin && now - (_stoppedAt[NextDeck] ?? now) < TimeSpan.FromSeconds(_options.LoadAfterStoppedSec))
                return (SetPlayStage.Loading, SetPlayReason.None);
            _nextSent = true;
            Load(NextDeck, next);
            if (!Holds(NextDeck, next))
                return _nextFailed ? (SetPlayStage.ByHand, SetPlayReason.LoadFailed) : (SetPlayStage.Loading, SetPlayReason.None);
        }

        if (!deck.IsPlaying) _nextSeen = true;
        if (deck.CanPlay)
        {
            _nextFailed = false;
            return HasGrid(deck) ? null : (SetPlayStage.ByHand, SetPlayReason.NeedsAnalysis);
        }
        return _nextFailed ? (SetPlayStage.ByHand, SetPlayReason.LoadFailed) : (SetPlayStage.Loading, SetPlayReason.None);
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) JudgeJoin(SetJoin? join)
    {
        if (join is null) return ByHand(SetPlayReason.Unplanned);
        if (join.State != JoinState.Ready) return ByHand(WhyNot(join.State));

        double toGo = join.FromBar - Bar(_currentDeck);
        bool near = toGo <= _options.ArmBars + BarReadToleranceBars;
        bool nextPlays = _decks.DeckFor(NextDeck).IsPlaying;
        // Jumped back well before the join: a new approach. (A join the DJ took over never gets here.)
        if (_joinSpent && !near && !nextPlays) ResetJoin();
        if (_joinSpent) return ByHand(_spentWhy);
        // The DJ brought the next song in without waiting for the join.
        if (nextPlays) return ByHand(SetPlayReason.TookOver);
        if (toGo <= BarReadToleranceBars) return Spend(SetPlayReason.JoinPassed);
        if (near && _decks.DeckFor(_currentDeck).IsPlaying && !UnderWay) return Arm(join);
        return (SetPlayStage.Planned, SetPlayReason.None, WholeBars(toGo));
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) Arm(SetJoin join)
    {
        _settle.Cancel();
        _transitions.Arm(NextDeck, new PlannedJoin(join.FromBar, join.ToBar, join.LengthBars, join.Style));
        if (!UnderWay)
            return Spend(_transitions.Stage == TransitionStage.Refused ? WhyRefused(_transitions.Why) : SetPlayReason.Refused);
        _ours = _wasUnderWay = true;
        return Mirror();
    }

    /// <summary>How the join we armed stands: when it has ended, this approach is used up.</summary>
    private void ReadOurs()
    {
        switch (_transitions.Stage)
        {
            case TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running:
                return;
            case TransitionStage.Done:
                // Mixed as planned; the DJ still has to stop the outgoing deck.
                Spend(SetPlayReason.None);
                break;
            case TransitionStage.Refused:
                Spend(WhyRefused(_transitions.Why));
                break;
            default:
                Spend(SetPlayReason.TookOver);
                break;
        }
        _ours = false;
    }

    private void CancelOurs()
    {
        // The conductor ignores this once the join is running: both decks carry on.
        if (_ours) _transitions.Cancel(NextDeck);
        _ours = false;
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) Mirror()
    {
        var join = _current!.ToNext!;
        double toGo = join.FromBar - Bar(_currentDeck);
        return _transitions.Stage == TransitionStage.Running
            ? (SetPlayStage.Running, SetPlayReason.None, WholeBars(toGo + join.LengthBars))
            : (SetPlayStage.Armed, SetPlayReason.None, WholeBars(toGo));
    }

    private (SetPlayStage Stage, SetPlayReason Why, int BarsToGo) Spend(SetPlayReason why)
    {
        _joinSpent = true;
        _spentWhy = why;
        return ByHand(why);
    }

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

    private SetPlayReason WhyRefused(TransitionRefusal why) => why switch
    {
        TransitionRefusal.LinePassed => SetPlayReason.JoinPassed,
        TransitionRefusal.TempoOutOfReach => SetPlayReason.TempoTooFar,
        TransitionRefusal.NoAnalysis => SetPlayReason.NeedsAnalysis,
        _ => SetPlayReason.Refused,
    };

    // ---- Decks ---------------------------------------------------------------------------------------------

    private void Load(int deck, SetSong song)
    {
        _runSongs.Add(song.Song.FilePath);
        Info($"loading into deck {deck + 1}: {song.Song.Title}");
        // A song that comes round again can find the copy it was mixed out of still on this deck: that one is played out, so
        // it is loaded afresh. The loader would otherwise leave a deck that holds the track as it is.
        _loader.Handle(new LoadTrackIntoDeck(deck, song.Song.FilePath, ReplacePlaying: false, _origin, Reload: true));
    }

    private bool Holds(int deck, SetSong song) =>
        _decks.DeckFor(deck).LoadedTrack is { } track && track.FilePath == song.Song.FilePath && !ReferenceEquals(track, _leftBehind[deck]);

    /// <summary>Empty, or holding a song this run is finished with; never the DJ's own.</summary>
    private bool IsFree(IDeckSession deck) => deck.LoadedTrack is not { } track || _runSongs.Contains(track.FilePath);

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
