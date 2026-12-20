using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's hot-cue pane: a cue chip beside the memory chip at the waveform's bottom right, and a card of
/// the eight pads that slides in over the waveform from the deck's right edge (<see cref="CueDeckCardViewModel"/>).
/// It overlays: the decks, waveforms and track list never move. The chip shows how many cues are set; the card
/// closes on click-away, on Esc and when the track ejects. Open or closed is presentation state and is not kept.</summary>
public sealed class CuePaneViewModel : INotifyPropertyChanged
{
    private readonly CuePaneOptions _options;
    private bool _open;

    public CuePaneViewModel(CueDeckCardViewModel card, IOptions<CuePaneOptions> options)
    {
        _options = options.Value;
        Card = card;
        card.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CueDeckCardViewModel.HasTrack))
            {
                Notify(nameof(HasTrack));
                if (!card.HasTrack) Close();
            }
            else if (e.PropertyName == nameof(CueDeckCardViewModel.SetCount)) Notify(nameof(SetCount));
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CueDeckCardViewModel Card { get; }

    public bool IsOpen => _open;

    /// <summary>The deck has a track loaded: the chip shows only then, and the card closes on eject.</summary>
    public bool HasTrack => Card.HasTrack;

    /// <summary>How many of the eight pads hold a cue (the chip's number).</summary>
    public int SetCount => Card.SetCount;

    /// <summary>The slide-in's length in milliseconds.</summary>
    public double SlideMs => _options.SlideMs;

    /// <summary>The slide back's length in milliseconds.</summary>
    public double CloseMs => _options.CloseMs;

    public string ChipTip => _open ? "Hide hot cues (Esc)" : "Hot cues";

    /// <summary>The chip clicked: slide the card in, or back out.</summary>
    public void Toggle() => SetOpen(!_open);

    /// <summary>Esc or a click away: slide the card back.</summary>
    public void Close() => SetOpen(false);

    private void SetOpen(bool open)
    {
        if (open == _open) return;
        _open = open;
        Notify(nameof(IsOpen)); Notify(nameof(ChipTip));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
