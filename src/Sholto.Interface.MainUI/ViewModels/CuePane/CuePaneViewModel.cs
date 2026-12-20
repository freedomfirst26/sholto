using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One deck's slide-out cue panel: a tab on the right edge of the deck, and a panel that slides out over the
/// deck's right side, level with it, showing that deck's <see cref="CueDeckCardViewModel"/>. It overlays: the decks,
/// waveforms and track list never move. Width (dragged from the panel's free edge) and open/closed are presentation
/// state, kept between runs in <see cref="ICuePaneStore"/> under the card's key.</summary>
public sealed class CuePaneViewModel : INotifyPropertyChanged
{
    private readonly ICuePaneStore? _store;
    private readonly CuePaneOptions _options;
    private readonly string _key;
    private double _width;
    private bool _open;

    public CuePaneViewModel(CueDeckCardViewModel card, string key, ICuePaneStore? store, IOptions<CuePaneOptions> options)
    {
        _store = store;
        _key = key;
        _options = options.Value;
        Card = card;
        _width = Clamp(_options.DefaultWidth);
        _open = _options.StartOpen;
        Restore(store?.Load(key));
        card.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(CueDeckCardViewModel.HasTrack)) return;
            Notify(nameof(HasTrack));
            if (!card.HasTrack) Close();
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CueDeckCardViewModel Card { get; }

    /// <summary>The panel's width in pixels while open.</summary>
    public double Width => _width;

    public bool IsOpen => _open;

    /// <summary>The deck has a track loaded: the tab and panel show only then, and the panel closes on eject.</summary>
    public bool HasTrack => Card.HasTrack;

    /// <summary>The width of the tab on the deck's right edge.</summary>
    public double TabWidth => _options.TabWidth;

    /// <summary>The control's width: the tab plus the panel.</summary>
    public double TotalWidth => _options.TabWidth + _width;

    /// <summary>The slide animation's length in milliseconds.</summary>
    public double SlideMs => _options.SlideMs;

    /// <summary>The slide back's length in milliseconds.</summary>
    public double CloseMs => _options.CloseMs;

    public string TabTip => _open ? "Hide cues (Esc)" : "Show cues";

    /// <summary>The divider dragged: the new width, clamped. Saved at <see cref="Commit"/>.</summary>
    public void SetWidth(double width)
    {
        var clamped = Clamp(width);
        if (clamped == _width) return;
        _width = clamped;
        Notify(nameof(Width)); Notify(nameof(TotalWidth));
    }

    /// <summary>The tab clicked: slide the panel out, or back.</summary>
    public void Toggle() => SetOpen(!_open);

    /// <summary>Esc: slide the panel back.</summary>
    public void Close() => SetOpen(false);

    private void SetOpen(bool open)
    {
        if (open == _open) return;
        _open = open;
        Notify(nameof(IsOpen)); Notify(nameof(TabTip));
        Commit();
    }

    /// <summary>The end of a drag, or a slide: keep width and state.</summary>
    public void Commit() => _store?.Save(_key, JsonSerializer.Serialize(new CuePaneSaved(_width, _open)));

    private double Clamp(double width) =>
        double.IsNaN(width) ? _options.DefaultWidth : Math.Clamp(width, _options.MinWidth, _options.MaxWidth);

    private void Restore(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            if (JsonSerializer.Deserialize<CuePaneSaved>(text) is not { } saved) return;
            if (double.IsFinite(saved.Width)) _width = Clamp(saved.Width);
            _open = saved.Open;
        }
        catch (JsonException) { /* Not usable: the defaults stand. */ }
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
