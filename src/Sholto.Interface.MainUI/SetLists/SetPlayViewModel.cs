using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Sholto.Data.Decks;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Timing;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The set while Sholto follows it: START, STOP and LOAD NEXT, each row's part in it, the countdown on the join, and the join both decks
/// show ahead of time. The DJ starts every song and queues every join; the App's set player says where that leaves the set, and this shows it. It reads the playing set
/// itself, because the list may be showing another one. There is one only while set lists and phrase transitions are both
/// on. Events and answers arrive on the app thread.</summary>
public sealed class SetPlayViewModel : INotifyPropertyChanged,
    IEventHandler<SetPlayChanged>, IEventHandler<SetListsChanged>, IEventHandler<DeckContentChanged>, IEventHandler<DeckFrame>
{
    // About a third of a pixel on the widest strip: a frame that moves less redraws nothing.
    private const double SmallestShownMove = 0.0005;

    private readonly ICommandSender _sender;
    private readonly IQueryAsker _asker;
    private readonly IAppThread _appThread;
    private readonly ILog _log;
    private readonly Dictionary<int, string?> _onDeck = [];

    private SetPlayChanged _state = new(Guid.Empty, SetPlayStage.Off, SetPlayReason.None, Guid.Empty, -1, Guid.Empty, -1, 0);
    private SetListDetail? _set;
    private int _asked;
    private SetJoinAhead? _ahead;
    private SetSongRowViewModel? _currentRow;

    public SetPlayViewModel(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppThread appThread, ILog log)
    {
        _sender = sender;
        _asker = asker;
        _appThread = appThread;
        _log = log;
        subscriber.Subscribe<SetPlayChanged>(this);
        subscriber.Subscribe<SetListsChanged>(this);
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckFrame>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The player moved on: the rows need <see cref="Mark"/> again.</summary>
    public event Action? Changed;

    /// <summary><see cref="JoinAhead"/> is another one, or gone, or the set started or stopped.</summary>
    public event Action? JoinAheadChanged;

    /// <summary>The set did not start, or stopped by itself, and why.</summary>
    public event Action<string>? Notice;

    public bool IsPlaying => _state.Stage != SetPlayStage.Off;

    public string ToggleTip => IsPlaying
        ? "Stop following the set. Both decks carry on"
        : "Follow this set. Sholto keeps the next song and its join ready; you load, start and mix every song";

    /// <summary>The next song is not on the other deck, and that deck is free to take it.</summary>
    public bool CanLoadNext => _state.Stage == SetPlayStage.LoadNext && _state.Reason != SetPlayReason.DeckBusy;

    public string LoadNextTip => _state.Stage == SetPlayStage.LoadNext
        ? _state.Reason == SetPlayReason.DeckBusy ? $"Stop deck {Deck(_state.NextDeck)} first: the next song goes there" : $"Load the next song into deck {Deck(_state.NextDeck)}"
        : "The next song is on its deck";

    /// <summary>The next join, with both songs on their decks and not queued yet; once the DJ queues it the phrase transition shows it.</summary>
    public SetJoinAhead? JoinAhead => _ahead;

    /// <summary>START this set, or STOP the one that plays.</summary>
    public void Toggle(Guid setId)
    {
        if (IsPlaying) _sender.Send(new StopSetList(new Origin(InterfaceIds.MainUI, "set-list", "stop")));
        else _sender.Send(new StartSetList(setId, Guid.Empty, new Origin(InterfaceIds.MainUI, "set-list", "start")));
    }

    public void LoadNext()
    {
        if (CanLoadNext) _sender.Send(new LoadNextSetSong(new Origin(InterfaceIds.MainUI, "set-list", "load-next")));
    }

    /// <summary>Gives each row of set <paramref name="setId"/>, and the join under it, its part in the playing set.</summary>
    public void Mark(Guid setId, IReadOnlyList<SetSongRowViewModel> rows)
    {
        var plays = IsPlaying && setId == _state.SetListId;
        var current = plays ? IndexOf(rows, _state.CurrentEntryId) : -1;
        var next = plays ? IndexOf(rows, _state.NextEntryId) : -1;
        // With a song from outside the set on air, the set has come as far as the song before the next one.
        var front = current >= 0 ? current : next;
        for (var i = 0; i < rows.Count; i++)
        {
            rows[i].Play = i == current ? Current() : i == next ? Next() : new SetSongPlay(i < front ? SetSongPart.Played : SetSongPart.None);
            if (rows[i].Join is not { } join) continue;
            join.Play = i == current && join.Join.ToEntryId == _state.NextEntryId ? Live()
                : i + 1 < front || i + 1 == current ? new SetJoinPlay(SetJoinIcon.Done, null, "Done")
                : null;
        }

        var row = current >= 0 ? rows[current] : null;
        if (_currentRow is { } old && old != row) old.PlayPosition = null;
        _currentRow = row;
        // A song the deck does not hold has no playhead; the next frame gives one back.
        if (row is not null && !HoldsCurrent()) row.PlayPosition = null;
    }

    void IEventHandler<SetPlayChanged>.Handle(in SetPlayChanged e)
    {
        var before = _state;
        _state = e;
        if (!IsPlaying)
        {
            _asked++;   // an answer still on its way is for a run that is over
            _set = null;
        }
        else if (e.SetListId != before.SetListId || before.Stage == SetPlayStage.Off) ReadSet();
        var toggled = IsPlaying != (before.Stage != SetPlayStage.Off);
        UpdateAhead(toggled);
        if (toggled)
        {
            Notify(nameof(IsPlaying));
            Notify(nameof(ToggleTip));
        }
        Notify(nameof(CanLoadNext));
        Notify(nameof(LoadNextTip));
        Changed?.Invoke();
        if (!IsPlaying && e.Reason != SetPlayReason.None) Notice?.Invoke(WhyOff(e.Reason));
    }

    /// <summary>The playing set was edited: its next join may sit on other bars.</summary>
    void IEventHandler<SetListsChanged>.Handle(in SetListsChanged e)
    {
        if (IsPlaying && !e.Deleted && e.SetListId == _state.SetListId) ReadSet();
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e) => _onDeck[e.Deck] = e.IsLoaded ? e.Track?.FilePath : null;

    void IEventHandler<DeckFrame>.Handle(in DeckFrame e)
    {
        if (_currentRow is not { } row || e.Deck != _state.CurrentDeck || !HoldsCurrent()) return;
        if (row.PlayPosition is { } shown && Math.Abs(shown - e.PlayPosition) < SmallestShownMove) return;
        row.PlayPosition = e.PlayPosition;
    }

    private bool HoldsCurrent() =>
        _currentRow is { } row && _onDeck.GetValueOrDefault(_state.CurrentDeck) is { } path && path == row.Song.FilePath;

    private void ReadSet() => _ = ReadSetAsync(_state.SetListId, ++_asked);

    private async Task ReadSetAsync(Guid id, int asked)
    {
        try
        {
            var set = await _asker.Ask<GetSetList, Task<SetListDetail?>>(new GetSetList(id)).ConfigureAwait(false);
            _appThread.Post(() =>
            {
                if (asked != _asked) return;
                _set = set;
                UpdateAhead();
            });
        }
        catch (Exception ex)
        {
            _log.Error($"the playing set could not be read: {ex.Message}");
        }
    }

    private void UpdateAhead(bool always = false)
    {
        var next = FindNext();
        SetJoinAhead? ahead = next is not null
            ? new SetJoinAhead(_state.CurrentDeck, _state.NextDeck, next.FromBar, next.ToBar, next.LengthBars)
            : null;
        if (!always && ahead == _ahead) return;
        _ahead = ahead;
        JoinAheadChanged?.Invoke();
    }

    /// <summary>The join ahead, once the set is read.</summary>
    private SetJoin? FindNext()
    {
        if (_state.Stage != SetPlayStage.Planned || _set?.Id != _state.SetListId) return null;
        var join = _set.Songs.FirstOrDefault(place => place.EntryId == _state.CurrentEntryId)?.ToNext;
        return join is not null && join.ToEntryId == _state.NextEntryId ? join : null;
    }

    // ---- Pictures and words --------------------------------------------------------------------

    private SetSongPlay Current() => new(SetSongPart.Current, _state.CurrentDeck, Tip: $"On deck {Deck(_state.CurrentDeck)}");

    private SetSongPlay Next()
    {
        var waiting = _state.Stage is SetPlayStage.LoadNext or SetPlayStage.Loading;
        var deck = Deck(_state.NextDeck);
        return new SetSongPlay(SetSongPart.Next, _state.NextDeck, waiting,
            !waiting ? $"Next, on deck {deck}" : _state.Stage == SetPlayStage.Loading ? $"Next: loading into deck {deck}" : _state.Reason switch
            {
                SetPlayReason.DeckBusy => $"Next. Stop deck {deck} to load it there",
                SetPlayReason.LoadFailed => $"Next, but it could not be loaded into deck {deck}",
                _ => $"Next. Load it into deck {deck} when you like",
            });
    }

    private SetJoinPlay? Live() => _state.Stage switch
    {
        SetPlayStage.LoadNext when _state.BarsToGo > 0 => new(null, _state.BarsToGo, $"The planned join is in {Bars(_state.BarsToGo)}: load the next song"),
        SetPlayStage.Planned => new(null, _state.BarsToGo, $"The planned join is in {Bars(_state.BarsToGo)}: press SHIFT + PLAY on deck {Deck(_state.NextDeck)} to queue it"),
        SetPlayStage.Armed => new(SetJoinIcon.Armed, _state.BarsToGo, $"Queued: the next song starts in {Bars(_state.BarsToGo)}"),
        SetPlayStage.Running => new(SetJoinIcon.Running, _state.BarsToGo, $"Mix now: {Bars(_state.BarsToGo)} to the OUT marker"),
        SetPlayStage.ByHand => ByHand(_state.Reason),
        _ => null,
    };

    /// <summary>Why there is no planned join to queue, in the same pictures the states of a join use. No reason means the join
    /// ran to its OUT marker: only the outgoing deck still has to stop.</summary>
    private SetJoinPlay ByHand(SetPlayReason why) => why switch
    {
        SetPlayReason.None => new(SetJoinIcon.Done, null, "Joined. Stop the outgoing deck when you like"),
        SetPlayReason.TookOver => new(SetJoinIcon.Running, null, "Both songs play: mix, and stop the old one when you like"),
        SetPlayReason.Unplanned => new(SetJoinIcon.Unplanned, null, "Not planned: SHIFT + PLAY starts the next song on the next phrase line"),
        SetPlayReason.TempoTooFar => new(SetJoinIcon.Tempo, null, "The tempos cannot be matched: mix this one by hand"),
        SetPlayReason.NeedsAnalysis => new(SetJoinIcon.Analyse, null, "A song needs analysing: mix this one by hand"),
        SetPlayReason.SongMissing => new(SetJoinIcon.Missing, null, "A song's file is missing: mix this one by hand"),
        SetPlayReason.LoadFailed => new(SetJoinIcon.Missing, null, "A song could not be loaded: mix this one by hand"),
        SetPlayReason.JoinPassed => new(SetJoinIcon.Check, null, "The song is past the planned bar: SHIFT + PLAY starts the next song on the next phrase line"),
        SetPlayReason.NeedsCheck => new(SetJoinIcon.Check, null, "This join needs a check: SHIFT + PLAY goes by the phrase lines"),
        _ => new(SetJoinIcon.Check, null, "Mix this one by hand"),
    };

    private string WhyOff(SetPlayReason why) => why switch
    {
        SetPlayReason.DeckBusy => "Couldn't start the set: both decks are playing",
        SetPlayReason.SongMissing => "Couldn't start the set: there is no song to start with",
        SetPlayReason.SetChanged => "The set stopped: it no longer holds the song that plays",
        _ => "Couldn't start the set: it could not be read",
    };

    private string Deck(int deck) => (deck + 1).ToString(CultureInfo.InvariantCulture);

    private string Bars(int bars) => bars.ToString(CultureInfo.InvariantCulture) + (bars == 1 ? " bar" : " bars");

    private int IndexOf(IReadOnlyList<SetSongRowViewModel> rows, Guid entryId)
    {
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].EntryId == entryId) return i;
        return -1;
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
