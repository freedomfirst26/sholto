using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's card in the cue pane: its eight hot-cue pads and its memory-cue / saved-loop list, kept in
/// step with the App's <see cref="DeckHotCuesChanged"/>. The pane is for managing hot cues: jumping stays on the
/// controller pads and the waveform, and memory cues and loops live in the memory overlay.</summary>
public sealed class CueDeckCardViewModel : INotifyPropertyChanged, IEventHandler<DeckHotCuesChanged>,
    IEventHandler<DeckContentChanged>
{
    private const int PadCount = 8;

    private readonly int _deck;
    private readonly ICommandSender _sender;
    private bool _hasTrack;
    private int _setCount;

    public CueDeckCardViewModel(int deck, IEventSubscriber subscriber, ICommandSender sender, CueTimeText time)
    {
        _deck = deck;
        _sender = sender;
        for (var i = 0; i < PadCount; i++) Pads.Add(new CuePadViewModel(deck, i, sender, time));
        subscriber.Subscribe<DeckContentChanged>(this);
        subscriber.Subscribe<DeckHotCuesChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Deck => _deck;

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
        if (count == _setCount) return;
        _setCount = count;
        Notify(nameof(SetCount));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
