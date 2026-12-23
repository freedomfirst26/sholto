using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.Controls.MemoryMarks;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>The hot-cue side of a deck's slide-out: its eight pads, kept in step with the App's
/// <see cref="DeckHotCuesChanged"/> and, for their bar numbers, the deck's grid. The memory cues and saved loops on the
/// other side are the deck's <see cref="Memory.MemoryListViewModel"/>.</summary>
public sealed class CueDeckCardViewModel : INotifyPropertyChanged, IEventHandler<DeckHotCuesChanged>,
    IEventHandler<DeckContentChanged>, IEventHandler<DeckSectionsChanged>
{
    private const int PadCount = MemoryMarkMetrics.HotCuePadCount;

    private readonly int _deck;
    private readonly ICommandSender _sender;
    private bool _hasTrack;
    private int _setCount;
    private bool _awaitingFirstCues;

    public CueDeckCardViewModel(int deck, IEventSubscriber subscriber, ICommandSender sender, IBarBeatFormatter positions)
    {
        _deck = deck;
        _sender = sender;
        for (var i = 0; i < PadCount; i++) Pads.Add(new CuePadViewModel(deck, i, sender, positions));
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckHotCuesChanged>(this);
        subscriber.Subscribe<DeckSectionsChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Deck => _deck;

    /// <summary>Raised once per load, with the hot-cue count, on the first <see cref="DeckHotCuesChanged"/> after the
    /// track finishes loading (later changes, such as setting a cue mid-set, do not raise it).</summary>
    public event Action<int>? FirstCuesAfterLoad;

    /// <summary>A track is loaded: pads can be set and cues added.</summary>
    public bool HasTrack => _hasTrack;

    public bool NoTrack => !_hasTrack;

    /// <summary>How many pads hold a cue.</summary>
    public int SetCount => _setCount;

    public ObservableCollection<CuePadViewModel> Pads { get; } = [];

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (e.Deck != _deck) return;
        var has = e.Track is not null && e.LoadState == DeckLoadState.Loaded;
        if (has == _hasTrack) return;
        _hasTrack = has;
        _awaitingFirstCues = has;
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
        var count = byPad.Count(c => c is not null);
        if (_awaitingFirstCues && _hasTrack)
        {
            _awaitingFirstCues = false;
            FirstCuesAfterLoad?.Invoke(count);
        }
        if (count == _setCount) return;
        _setCount = count;
        Notify(nameof(SetCount));
    }

    void IEventHandler<DeckSectionsChanged>.Handle(in DeckSectionsChanged e)
    {
        if (e.Deck != _deck) return;
        foreach (var pad in Pads) pad.SetGrid(e.FirstDownbeatSec, e.BarPeriodSec);
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
