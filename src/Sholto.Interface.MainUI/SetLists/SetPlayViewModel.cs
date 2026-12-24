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

/// <summary>The set while it plays: START and STOP, each row's part in it, the countdown on the join, and the join both decks
/// show ahead of time. The App's set player decides everything; this shows what it last said. It reads the playing set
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
    private JoinStyle? _nextStyle;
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

    /// <summary><see cref="JoinAhead"/> or <see cref="NextStyle"/> is another one, or gone, or the set started or stopped.</summary>
    public event Action? JoinAheadChanged;

    /// <summary>The set did not start, or stopped by itself, and why.</summary>
    public event Action<string>? Notice;

    public bool IsPlaying => _state.Stage != SetPlayStage.Off;

    public string ToggleTip => IsPlaying
        ? "Stop following the set. Both decks carry on"
        : "Play this set. Sholto loads each next song and brings it in on its bar; you press the first PLAY and mix";

    /// <summary>The next join, from the moment it is planned until it arms; from then on the phrase transition shows it.</summary>
    public SetJoinAhead? JoinAhead => _ahead;

    /// <summary>Blend or cut, for the join the player has armed or is running. Null before that: a transition that counts down
    /// then was queued by hand.</summary>
    public JoinStyle? NextStyle => _nextStyle;

    /// <summary>START this set, or STOP the one that plays.</summary>
    public void Toggle(Guid setId)
    {
        if (IsPlaying) _sender.Send(new StopSetList(new Origin(InterfaceIds.MainUI, "set-list", "stop")));
        else _sender.Send(new StartSetList(setId, Guid.Empty, new Origin(InterfaceIds.MainUI, "set-list", "start")));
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
        SetJoinAhead? ahead = next is not null && _state.Stage == SetPlayStage.Planned
            ? new SetJoinAhead(_state.CurrentDeck, _state.NextDeck, next.FromBar, next.ToBar, next.LengthBars)
            : null;
        var style = _state.Stage == SetPlayStage.Planned ? null : next?.Style;
        if (!always && ahead == _ahead && style == _nextStyle) return;
        _ahead = ahead;
        _nextStyle = style;
        JoinAheadChanged?.Invoke();
    }

    /// <summary>The join being counted down to or run, once the set is read.</summary>
    private SetJoin? FindNext()
    {
        if (_state.Stage is not (SetPlayStage.Planned or SetPlayStage.Armed or SetPlayStage.Running) || _set?.Id != _state.SetListId) return null;
        var join = _set.Songs.FirstOrDefault(place => place.EntryId == _state.CurrentEntryId)?.ToNext;
        return join is not null && join.ToEntryId == _state.NextEntryId ? join : null;
    }

    // ---- Pictures and words --------------------------------------------------------------------

    private SetSongPlay Current() => new(SetSongPart.Current, _state.CurrentDeck, Tip: $"On deck {Deck(_state.CurrentDeck)}");

    private SetSongPlay Next()
    {
        var waiting = _state.Stage == SetPlayStage.Loading;
        var deck = Deck(_state.NextDeck);
        return new SetSongPlay(SetSongPart.Next, _state.NextDeck, waiting,
            !waiting ? $"Next, on deck {deck}" : _state.Reason == SetPlayReason.DeckBusy ? $"Next, once deck {deck} is free" : $"Next: loading into deck {deck}");
    }

    private SetJoinPlay? Live() => _state.Stage switch
    {
        SetPlayStage.Planned => new(null, _state.BarsToGo, $"Joins in {Bars(_state.BarsToGo)}"),
        SetPlayStage.Armed => new(SetJoinIcon.Armed, _state.BarsToGo, $"Armed: the next song comes in in {Bars(_state.BarsToGo)}"),
        SetPlayStage.Running => new(SetJoinIcon.Running, _state.BarsToGo, $"Mix now: {Bars(_state.BarsToGo)} left"),
        SetPlayStage.ByHand => ByHand(_state.Reason),
        _ => null,
    };

    /// <summary>Why the DJ mixes this one, in the same pictures the states of a join use. No reason means the join ran and
    /// ended: only the outgoing deck still has to stop.</summary>
    private SetJoinPlay ByHand(SetPlayReason why) => why switch
    {
        SetPlayReason.None => new(SetJoinIcon.Done, null, "Joined. Stop the outgoing deck when you like"),
        SetPlayReason.TookOver => new(SetJoinIcon.Running, null, "You took over: mix this one by hand"),
        SetPlayReason.Unplanned => new(SetJoinIcon.Unplanned, null, "Not planned: mix this one by hand"),
        SetPlayReason.TempoTooFar => new(SetJoinIcon.Tempo, null, "The two tempos are too far apart: mix this one by hand"),
        SetPlayReason.NeedsAnalysis => new(SetJoinIcon.Analyse, null, "A song needs analysing: mix this one by hand"),
        SetPlayReason.SongMissing => new(SetJoinIcon.Missing, null, "A song's file is missing: mix this one by hand"),
        SetPlayReason.LoadFailed => new(SetJoinIcon.Missing, null, "A song could not be loaded: mix this one by hand"),
        SetPlayReason.JoinPassed => new(SetJoinIcon.Check, null, "The song is past the join: mix this one by hand"),
        SetPlayReason.NeedsCheck => new(SetJoinIcon.Check, null, "This join needs a check: mix this one by hand"),
        _ => new(SetJoinIcon.Check, null, "Sholto could not do this join: mix this one by hand"),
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
