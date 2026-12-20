using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's card in the cue pane: its eight hot-cue pads and its memory-cue / saved-loop list, kept in
/// step with the App's <see cref="DeckHotCuesChanged"/> and <see cref="DeckMemoryChanged"/>. The pane is for
/// managing cues: jumping stays on the controller pads and the waveform.</summary>
public sealed class CueDeckCardViewModel : INotifyPropertyChanged, IEventHandler<DeckHotCuesChanged>,
    IEventHandler<DeckMemoryChanged>, IEventHandler<DeckContentChanged>
{
    private const int PadCount = 8;

    private readonly int _deck;
    private readonly ICommandSender _sender;
    private readonly IMemoryCommands _memory;
    private readonly CueTimeText _time;
    private readonly Dictionary<int, CueMemoryRowViewModel> _rowsById = [];
    private string _trackTitle = "";
    private bool _hasTrack;

    public CueDeckCardViewModel(int deck, IEventSubscriber subscriber, ICommandSender sender, IMemoryCommands memory, CueTimeText time)
    {
        _deck = deck;
        _sender = sender;
        _memory = memory;
        _time = time;
        for (var i = 0; i < PadCount; i++) Pads.Add(new CuePadViewModel(deck, i, sender, time));
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckHotCuesChanged>(this);
        subscriber.Subscribe<DeckMemoryChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Deck => _deck;

    /// <summary>"DECK 1" / "DECK 2".</summary>
    public string Title => $"DECK {_deck + 1}";

    public string TrackTitle => _trackTitle;

    /// <summary>A track is loaded: pads can be set and cues added.</summary>
    public bool HasTrack => _hasTrack;

    public bool NoTrack => !_hasTrack;

    public ObservableCollection<CuePadViewModel> Pads { get; } = [];

    public ObservableCollection<CueMemoryRowViewModel> Memory { get; } = [];

    public bool MemoryEmpty => Memory.Count == 0;

    /// <summary>The "+": save a memory cue at the playhead (or the running loop as a saved loop), as MEMORY does.</summary>
    public void AddMemory()
    {
        if (_hasTrack) _sender.Send(new AddMarker(_deck, new Origin(InterfaceIds.MainUI, $"deck{_deck + 1}.cuepane", "add-memory", _deck)));
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (e.Deck != _deck) return;
        var has = e.Track is not null && e.LoadState == DeckLoadState.Loaded;
        var title = e.Track is { } t ? (string.IsNullOrWhiteSpace(t.Artist) ? t.Title : $"{t.Artist} – {t.Title}") : "";
        if (title != _trackTitle) { _trackTitle = title; Notify(nameof(TrackTitle)); }
        if (has == _hasTrack) return;
        _hasTrack = has;
        foreach (var pad in Pads) pad.SetCanSet(has);
        Notify(nameof(HasTrack));
        Notify(nameof(NoTrack));
    }

    void IEventHandler<DeckHotCuesChanged>.Handle(in DeckHotCuesChanged e)
    {
        if (e.Deck != _deck) return;
        var byPad = new HotCue?[PadCount];
        foreach (var cue in e.Cues)
            if ((uint)cue.Pad < PadCount) byPad[cue.Pad] = cue;
        for (var i = 0; i < PadCount; i++) Pads[i].SetCue(byPad[i]);
    }

    void IEventHandler<DeckMemoryChanged>.Handle(in DeckMemoryChanged e)
    {
        if (e.Deck != _deck) return;
        var keep = new HashSet<int>();
        for (var i = 0; i < e.Points.Length; i++)
        {
            var point = e.Points[i];
            keep.Add(point.Id);
            if (!_rowsById.TryGetValue(point.Id, out var row))
            {
                row = new CueMemoryRowViewModel(_memory, _time);
                _rowsById[point.Id] = row;
                Memory.Insert(Math.Min(i, Memory.Count), row);
            }
            row.Update(point);
            var at = Memory.IndexOf(row);
            if (at != i) Memory.Move(at, Math.Min(i, Memory.Count - 1));
        }
        foreach (var id in _rowsById.Keys.Where(id => !keep.Contains(id)).ToList())
        {
            Memory.Remove(_rowsById[id]);
            _rowsById.Remove(id);
        }
        Notify(nameof(MemoryEmpty));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
