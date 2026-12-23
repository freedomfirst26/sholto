using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's slide-out: a card whose first few pixels show at the deck's right edge as the tab, and which slides
/// out over the waveform as one piece. A switch on it picks what it lists: the eight hot-cue pads
/// (<see cref="CueDeckCardViewModel"/>), or the track's memory cues and saved loops (<see cref="MemoryListViewModel"/>).
/// It overlays: the decks, waveforms and track list never move. The card closes on click-away, on Esc and when the track
/// ejects. It opens by itself on loading a track with hot cues, or on the memory side when the track has only memory cues or
/// saved loops; opened by hand it starts on the hot cues. Open or closed is presentation state and is not kept.</summary>
public sealed class CuePaneViewModel : INotifyPropertyChanged
{
    private readonly CuePaneOptions _options;
    private readonly IMotionPreference _motion;
    private bool _open;
    private bool _memorySide;
    private bool _awaitingMemory;   // the loaded track's memory list has not come yet
    private bool _noHotCues;        // its hot-cue list has, and is empty

    public CuePaneViewModel(CueDeckCardViewModel card, MemoryListViewModel memory, IOptions<CuePaneOptions> options, IMotionPreference motion)
    {
        _options = options.Value;
        _motion = motion;
        Card = card;
        Memory = memory;
        // Only the first list of each kind after a load counts, so setting a cue mid-set never pops it open. The two come
        // from separate reads, in either order.
        card.FirstCuesAfterLoad += count =>
        {
            _noHotCues = count == 0;
            var memoryOnly = _noHotCues && !_awaitingMemory && memory.Count > 0;
            if (count > 0 || memoryOnly) OpenOn(memoryOnly);
            else Close();
        };
        memory.PointsArrived += count =>
        {
            if (!_awaitingMemory) return;
            _awaitingMemory = false;
            if (_noHotCues && count > 0 && !_open) OpenOn(memorySide: true);
        };
        card.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CueDeckCardViewModel.HasTrack))
            {
                _awaitingMemory = card.HasTrack;
                _noHotCues = false;
                Notify(nameof(HasTrack));
                if (!card.HasTrack) Close();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The view should bring this memory row into sight and open its popover (Rename on the waveform).</summary>
    public event Action<MemoryRowViewModel>? MemoryEditRequested;

    public CueDeckCardViewModel Card { get; }

    /// <summary>The deck's memory cues and saved loops: the card's other side.</summary>
    public MemoryListViewModel Memory { get; }

    /// <summary>The card lists the memory cues and saved loops.</summary>
    public bool IsMemorySide => _memorySide;

    /// <summary>The card lists the hot cues, as it always does while closed.</summary>
    public bool IsHotSide => !_memorySide;

    public bool IsOpen => _open;

    /// <summary>The deck has a track loaded: the tab shows only then, and the card closes on eject.</summary>
    public bool HasTrack => Card.HasTrack;

    /// <summary>The slide-in's length in milliseconds.</summary>
    public double SlideMs => _options.SlideMs;

    /// <summary>The slide back's length in milliseconds.</summary>
    public double CloseMs => _options.CloseMs;

    /// <summary>The hover slide's length in milliseconds, out and back.</summary>
    public double HoverMs => _options.HoverMs;

    /// <summary>The part of a full slide over which the flags change size (<see cref="CuePaneOptions.FlagGrowShare"/>).</summary>
    public double FlagGrowShare => _options.FlagGrowShare;

    /// <summary>Reduced motion: the card jumps to where it is going instead of sliding.</summary>
    public bool ReducedMotion => _motion.Reduced;

    public string TabTip => _open ? "Hide cues (Esc)" : "Hot cues and memory cues";

    /// <summary>The tab clicked: slide the card out, on the hot cues, or back.</summary>
    public void Toggle()
    {
        if (_open) Close();
        else OpenOn(memorySide: false);
    }

    /// <summary>The switch's two halves.</summary>
    public void ShowHotCues() => SetSide(memory: false);

    public void ShowMemory() => SetSide(memory: true);

    /// <summary>Rename in a flag's menu on the waveform: the memory side slides out with that row's popover open.</summary>
    public void EditMemory(int id)
    {
        if (Memory.RowFor(id) is not { } row) return;
        OpenOn(memorySide: true);
        MemoryEditRequested?.Invoke(row);
    }

    /// <summary>Esc or a click away: slide the card back.</summary>
    public void Close() => SetOpen(false);

    private void OpenOn(bool memorySide)
    {
        SetSide(memorySide);
        SetOpen(true);
    }

    private void SetSide(bool memory)
    {
        if (memory == _memorySide) return;
        _memorySide = memory;
        Notify(nameof(IsMemorySide)); Notify(nameof(IsHotSide));
    }

    private void SetOpen(bool open)
    {
        if (open == _open) return;
        _open = open;
        Notify(nameof(IsOpen)); Notify(nameof(TabTip));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
