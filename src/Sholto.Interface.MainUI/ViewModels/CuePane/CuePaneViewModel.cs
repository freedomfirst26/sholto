using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's hot-cue pane: a tab on the deck's right edge, and a card of
/// the eight pads that slides in over the waveform from the deck's right edge (<see cref="CueDeckCardViewModel"/>).
/// It overlays: the decks, waveforms and track list never move. The card
/// closes on click-away, on Esc and when the track ejects, and opens by itself on loading a track that has hot cues. Open or closed is presentation state and is not kept.</summary>
public sealed class CuePaneViewModel : INotifyPropertyChanged
{
    private readonly CuePaneOptions _options;
    private bool _open;

    public CuePaneViewModel(CueDeckCardViewModel card, IOptions<CuePaneOptions> options)
    {
        _options = options.Value;
        Card = card;
        // A freshly loaded track with hot cues opens the pane by itself; one without leaves it closed. Only the first
        // snapshot after a load counts, so setting a cue mid-set never pops it open.
        card.FirstCuesAfterLoad += count => SetOpen(count > 0);
        card.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CueDeckCardViewModel.HasTrack))
            {
                Notify(nameof(HasTrack));
                if (!card.HasTrack) Close();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CueDeckCardViewModel Card { get; }

    public bool IsOpen => _open;

    /// <summary>The deck has a track loaded: the tab shows only then, and the card closes on eject.</summary>
    public bool HasTrack => Card.HasTrack;

    /// <summary>The slide-in's length in milliseconds.</summary>
    public double SlideMs => _options.SlideMs;

    /// <summary>The slide back's length in milliseconds.</summary>
    public double CloseMs => _options.CloseMs;

    public string TabTip => _open ? "Hide hot cues (Esc)" : "Hot cues";

    /// <summary>The tab clicked: slide the card in, or back out.</summary>
    public void Toggle() => SetOpen(!_open);

    /// <summary>Esc or a click away: slide the card back.</summary>
    public void Close() => SetOpen(false);

    private void SetOpen(bool open)
    {
        if (open == _open) return;
        _open = open;
        Notify(nameof(IsOpen)); Notify(nameof(TabTip));
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
