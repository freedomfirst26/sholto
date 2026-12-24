using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Input;
using Sholto.Data.Library;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The set in the list area: which of the two lists is shown, the open set's rows and header, and the DJ's
/// edits. The App owns every set; this shows what it last said. An edit is one <see cref="SaveSetList"/> carrying the
/// revision shown, and while its answer is on the way no other edit starts. Events and answers arrive on the app thread.</summary>
public sealed class SetListViewModel : INotifyPropertyChanged,
    IEventHandler<LibraryDatabaseAttached>, IEventHandler<SetListsChanged>, IEventHandler<SetListWriteFinished>,
    IEventHandler<LibraryRowsChanged>, IEventHandler<TrackSummaryChanged>
{
    private readonly ICommandSender _sender;
    private readonly IQueryAsker _asker;
    private readonly IAppThread _appThread;
    private readonly IThemeContext _theme;
    private readonly TrackListViewModel _trackList;
    private readonly IJoinPanelViewModelFactory _joinPanels;
    private readonly ISongOverviewCache _overviews;
    private readonly ILog _log;
    private readonly SetJoinOnDecks? _onDecks;

    private IReadOnlyList<SetListSummary> _sets = [];
    private bool _setsKnown;
    private int _setsAsked;
    private Guid _openId;
    private SetListDetail? _set;
    private SetListChips? _chips;
    private bool _isShown;
    private bool _reading;
    private bool _readAgain;
    private Guid _writing;
    private (SetJoinViewModel Join, SetJoinDraft Draft)? _next;   // the last join edit made while an answer was on its way
    private int _selectedIndex = -1;
    private Guid _dragged;
    private int _dropGap;

    public SetListViewModel(ICommandSender sender, IQueryAsker asker, IEventSubscriber subscriber, IAppThread appThread,
        IThemeContext theme, TrackListViewModel trackList, SetPickerViewModel picker, ISongOverviewCache overviews,
        IJoinPanelViewModelFactory joinPanels, ILog log, SetPlayViewModel? play = null,
        SetJoinOnDecks? onDecks = null)
    {
        _sender = sender;
        _asker = asker;
        _appThread = appThread;
        _theme = theme;
        _trackList = trackList;
        _joinPanels = joinPanels;
        _overviews = overviews;
        _log = log;
        _onDecks = onDecks;
        Picker = picker;
        Picker.Chosen += Open;
        Play = play;
        if (play is not null)
        {
            play.Changed += MarkPlay;
            play.Notice += text => Notice?.Invoke(text);
        }
        subscriber.Subscribe<LibraryDatabaseAttached>(this);
        subscriber.Subscribe<SetListsChanged>(this);
        subscriber.Subscribe<SetListWriteFinished>(this);
        subscriber.Subscribe<LibraryRowsChanged>(this);
        subscriber.Subscribe<TrackSummaryChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Something the DJ should be told: an edit that was not saved, and why.</summary>
    public event Action<string>? Notice;

    /// <summary>The pencil of an open join was pressed: open the transition editor on it.</summary>
    public event Action<JoinPanelViewModel>? EditJoinRequested;

    public SetPickerViewModel Picker { get; }

    /// <summary>The set while Sholto follows it; null while phrase transitions are off, and then there is no START.</summary>
    public SetPlayViewModel? Play { get; }

    public ObservableCollection<SetSongRowViewModel> Rows { get; } = [];

    /// <summary>The list area shows the set, not the Track List.</summary>
    public bool IsShown
    {
        get => _isShown;
        set
        {
            if (_isShown == value) return;
            _isShown = value;
            Picker.IsOpen = false;
            CancelDrag();
            ShowOnDecks();
            Notify();
            // Songs may have been analysed, moved or re-gridded while the set was out of sight.
            if (value) ReadOpenSet();
        }
    }

    /// <summary>There is a set to show. Without one the area holds only the large dim picture.</summary>
    public bool HasSet => _set is not null;

    /// <summary>The library knows of no set at all.</summary>
    public bool HasNoSets => _set is null && _sets.Count == 0;

    public string Name => _set?.Name ?? "";

    public SetListChips? Chips => _chips;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value) return;
            _selectedIndex = value;
            Notify();
        }
    }

    // ---- What the App says ---------------------------------------------------------------------

    /// <summary>The database is announced a moment before the set list store is attached, so the sets are asked for later.</summary>
    void IEventHandler<LibraryDatabaseAttached>.Handle(in LibraryDatabaseAttached e)
    {
        if (e.Available) _appThread.Post(ReadSets);
    }

    /// <summary>A set was saved or deleted, by Claude or here. A new set becomes the open one unless the DJ is looking at
    /// another; the very first set also turns the area to the sets, if no Track List is in the way.</summary>
    void IEventHandler<SetListsChanged>.Handle(in SetListsChanged e)
    {
        var id = e.SetListId;
        var isNew = !e.Deleted && _setsKnown && _sets.All(set => set.Id != id);
        var isFirst = isNew && _sets.Count == 0 && e.Revision == 1;
        if (e.Deleted && id == _openId) _openId = Guid.Empty;
        if (isNew && (!_isShown || _openId == Guid.Empty)) _openId = id;

        if (isFirst && _trackList.IsEmpty) IsShown = true;
        if (id == _openId && !(_set?.Id == id && _set.Revision >= e.Revision)) ReadOpenSet();
        ReadSets();
    }

    void IEventHandler<SetListWriteFinished>.Handle(in SetListWriteFinished e)
    {
        if (e.RequestId != _writing) return;
        _writing = Guid.Empty;
        var next = _next;
        _next = null;
        if (e.Detail is { } saved)
        {
            // A join the DJ went on changing keeps what is on screen: the rest of the edit goes out now.
            if (next is null) OpenJoin?.Panel!.Settle();
            if (saved.Id == _openId) Show(saved);
            if (next is { } edit && Rows.Any(row => row.Join == edit.Join)) SaveJoin(edit.Join, edit.Draft);
            return;
        }
        OpenJoin?.Panel!.Settle();
        if (e.Result == SetListWriteResult.Stale) Notice?.Invoke("The set had changed. This is the newer one");
        else if (e.Result != SetListWriteResult.Saved) Notice?.Invoke($"Couldn't change the set: {e.Problem}");
        ReadOpenSet();
    }

    /// <summary>A scan or a restored list: files may have come back, or gone.</summary>
    void IEventHandler<LibraryRowsChanged>.Handle(in LibraryRowsChanged e) => ReadOpenSet();

    void IEventHandler<TrackSummaryChanged>.Handle(in TrackSummaryChanged e)
    {
        var trackId = e.Summary.TrackId;
        if (_set is not null && _set.Songs.Any(place => place.Song.TrackId == trackId)) ReadOpenSet();
    }

    private void ReadSets() => _ = ReadSetsAsync(++_setsAsked);

    private async Task ReadSetsAsync(int asked)
    {
        try
        {
            var sets = await _asker.Ask<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(new GetSetLists()).ConfigureAwait(false);
            _appThread.Post(() => ShowSets(sets, asked));
        }
        catch (Exception ex)
        {
            _log.Error($"the set lists could not be read: {ex.Message}");
        }
    }

    private void ShowSets(IReadOnlyList<SetListSummary> sets, int asked)
    {
        if (asked != _setsAsked) return;   // a newer answer is on its way
        _sets = sets;
        _setsKnown = true;
        if (sets.All(set => set.Id != _openId))
        {
            _openId = sets.Count > 0 ? sets[0].Id : Guid.Empty;
            ReadOpenSet();
        }
        Picker.Show(sets, _openId);
        Notify(nameof(HasNoSets));
    }

    /// <summary>Reads the open set again while it is on screen. A read asked for during another one runs once after it.</summary>
    private void ReadOpenSet()
    {
        if (_openId == Guid.Empty)
        {
            Show(null);
            return;
        }
        if (!_isShown) return;
        if (_reading)
        {
            _readAgain = true;
            return;
        }
        _reading = true;
        _ = ReadOpenSetAsync(_openId);
    }

    private async Task ReadOpenSetAsync(Guid id)
    {
        SetListDetail? set = null;
        try
        {
            set = await _asker.Ask<GetSetList, Task<SetListDetail?>>(new GetSetList(id)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Error($"the set list could not be read: {ex.Message}");
        }
        _appThread.Post(() => FinishRead(id, set));
    }

    private void FinishRead(Guid id, SetListDetail? set)
    {
        _reading = false;
        // An answer older than what is shown (a save landed meanwhile) or for a set no longer open is dropped.
        if (set is not null && id == _openId && !(_set?.Id == id && _set.Revision > set.Revision)) Show(set);
        if (!_readAgain && id == _openId) return;
        _readAgain = false;
        ReadOpenSet();
    }

    /// <summary>Brings the rows to <paramref name="set"/> with the fewest edits, so the list keeps its scroll position,
    /// its highlighted song and its open join.</summary>
    private void Show(SetListDetail? set)
    {
        var selected = SelectedRow?.EntryId;
        var selectedAt = _selectedIndex;
        if (_set?.Id != set?.Id)
        {
            CancelDrag();
            selected = null;
            selectedAt = -1;
        }
        _set = set;
        _chips = set is null ? null : new SetListChips(set);

        var places = set?.Songs ?? [];
        _overviews.KeepOnly(places.Select(place => place.Song.TrackId));
        var kept = places.Select(place => place.EntryId).ToHashSet();
        for (var i = Rows.Count - 1; i >= 0; i--)
            if (!kept.Contains(Rows[i].EntryId)) Rows.RemoveAt(i);
        for (var i = 0; i < places.Count; i++)
        {
            var at = IndexOf(places[i].EntryId);
            if (at < 0) Rows.Insert(i, new SetSongRowViewModel(places[i].EntryId, _theme, _overviews));
            else if (at != i) Rows.Move(at, i);
            Rows[i].Apply(places[i], i + 1, i > 0 ? places[i - 1] : null);
        }
        if (OpenJoin is { } open) ShowPanel(open);

        MarkPlay();
        ShowOnDecks();

        // The highlighted song stays highlighted; when it was removed, the one that took its place is.
        var index = selected is { } id ? IndexOf(id) : -1;
        SelectedIndex = index >= 0 ? index : Math.Min(selectedAt, Rows.Count - 1);
        Notify(nameof(HasSet));
        Notify(nameof(HasNoSets));
        Notify(nameof(Name));
        Notify(nameof(Chips));
    }

    private void MarkPlay()
    {
        if (_set is { } set) Play?.Mark(set.Id, Rows);
    }

    /// <summary>The decks show the open set's joins only while it is on screen.</summary>
    private void ShowOnDecks() => _onDecks?.Show(_isShown ? _set : null);

    // ---- What the DJ does ----------------------------------------------------------------------

    /// <summary>Show another set.</summary>
    public void Open(Guid id)
    {
        if (id == _openId) return;
        _openId = id;
        Picker.Show(_sets, _openId);
        ReadOpenSet();
    }

    /// <summary>START the open set, or STOP the one that plays.</summary>
    public void TogglePlay()
    {
        if (_set is { } set) Play?.Toggle(set.Id);
    }

    /// <summary>LOAD NEXT: the followed set's next song onto the free deck.</summary>
    public void LoadNext() => Play?.LoadNext();

    /// <summary>Open <paramref name="join"/> in place, or close it; any other closes.</summary>
    public void ToggleJoin(SetJoinViewModel join)
    {
        var opens = !join.IsOpen;
        if (OpenJoin is { } open) open.Panel = null;
        if (!opens) return;
        join.Panel = _joinPanels.Create(draft => SaveJoin(join, draft), panel => EditJoinRequested?.Invoke(panel));
        ShowPanel(join);
    }

    private SetJoinViewModel? OpenJoin => Rows.FirstOrDefault(row => row.Join is { IsOpen: true })?.Join;

    private void ShowPanel(SetJoinViewModel join)
    {
        var from = IndexOf(join.Join.FromEntryId);
        if (from >= 0 && from + 1 < Rows.Count) join.Panel!.Show(Rows[from].Song, Rows[from + 1].Song, join.Join);
    }

    /// <summary>The keys that act on the set while it is shown. True: the key is spent, so it never reaches the hidden
    /// Track List.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        if (modifiers == KeyModifiers.Alt && key is >= Key.D0 and <= Key.D5 or >= Key.NumPad0 and <= Key.NumPad5) return true;
        if (modifiers != KeyModifiers.None) return false;
        switch (key)
        {
            case Key.Escape:
                return ClosePickerOrJoin();
            case Key.Delete:
                RemoveSelected();
                return true;
            case Key.Up or Key.Down:
                if (Rows.Count > 0) SelectedIndex = Math.Clamp(_selectedIndex + (key == Key.Up ? -1 : 1), 0, Rows.Count - 1);
                return true;
            case Key.Enter:
                return true;
            default:
                return false;
        }
    }

    private bool ClosePickerOrJoin()
    {
        if (Picker.IsOpen)
        {
            Picker.IsOpen = false;
            return true;
        }
        if (OpenJoin is not { } open) return false;
        open.Panel = null;
        return true;
    }

    public void RemoveSelected()
    {
        if (SelectedRow is { } row) Save(Rows.Where(other => other != row), "delete");
    }

    public bool IsDragging => _dragged != Guid.Empty;

    /// <summary>The grip of <paramref name="row"/> was pressed.</summary>
    public void BeginDrag(SetSongRowViewModel row)
    {
        _dragged = row.EntryId;
        _dropGap = Rows.IndexOf(row);
    }

    /// <summary>The song would land in <paramref name="gap"/>: 0 is above the first row, the row count below the last.</summary>
    public void UpdateDrag(int gap)
    {
        if (IsDragging) _dropGap = Math.Clamp(gap, 0, Rows.Count);
    }

    public void CompleteDrag()
    {
        var from = IsDragging ? IndexOf(_dragged) : -1;
        // A gap below the dragged row moves up by one once the row leaves its place.
        var to = _dropGap > from ? _dropGap - 1 : _dropGap;
        CancelDrag();
        if (from < 0 || to == from) return;
        var order = Rows.ToList();
        order.RemoveAt(from);
        order.Insert(Math.Min(to, order.Count), Rows[from]);
        Save(order, "drag");
    }

    public void CancelDrag() => _dragged = Guid.Empty;

    /// <summary>A theme switch recolours the key chips.</summary>
    public void RefreshThemeBindings()
    {
        foreach (var row in Rows) row.RefreshThemeBindings();
        OpenJoin?.Panel!.RefreshThemeBindings();
    }

    /// <summary>One join, as the DJ left it. While another edit's answer is on its way it waits, and only the last one
    /// is kept.</summary>
    private void SaveJoin(SetJoinViewModel join, SetJoinDraft draft)
    {
        if (_set is not { } set) return;
        if (_writing != Guid.Empty)
        {
            _next = (join, draft);
            return;
        }
        _writing = Guid.NewGuid();
        _sender.Send(new SetJoins(_writing, set.Id, set.Revision, [draft], new Origin(InterfaceIds.MainUI, "set-list", "join")));
    }

    private void Save(IEnumerable<SetSongRowViewModel> order, string gesture)
    {
        if (_set is not { } set || _writing != Guid.Empty) return;
        var songs = order.Select(row => new SetSongDraft(row.Song.TrackId, row.EntryId)).ToArray();
        // Known before the send: a refusal can be answered while the command is still being sent.
        _writing = Guid.NewGuid();
        _sender.Send(new SaveSetList(_writing, set.Id, set.Revision, Name: null, songs, new Origin(InterfaceIds.MainUI, "set-list", gesture)));
    }

    private SetSongRowViewModel? SelectedRow => _selectedIndex >= 0 && _selectedIndex < Rows.Count ? Rows[_selectedIndex] : null;

    private int IndexOf(Guid entryId)
    {
        for (var i = 0; i < Rows.Count; i++)
            if (Rows[i].EntryId == entryId) return i;
        return -1;
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
