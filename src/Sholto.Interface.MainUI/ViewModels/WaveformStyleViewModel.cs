using System.ComponentModel;
using Sholto.Data.Appearance;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Controls.WaveformStyles;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Which waveform style the decks draw. Presentation state; the App only persists the chosen id. Two values,
/// because the Layout Wizard previews live: <see cref="Shown"/> is what the decks draw right now;
/// <see cref="Chosen"/> is what the user committed to (and what is saved).</summary>
public sealed class WaveformStyleViewModel : INotifyPropertyChanged
{
    private readonly IWaveformStyles _styles;
    private readonly ICommandSender _sender;
    private IWaveformStyleStrategy _shown;
    private IWaveformStyleStrategy _chosen;

    public WaveformStyleViewModel(IWaveformStyles styles, ICommandSender sender)
    {
        _styles = styles;
        _sender = sender;
        _shown = styles.Default;
        _chosen = styles.Default;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IReadOnlyList<IWaveformStyleStrategy> All => _styles.All;

    public bool IsEnabled(IWaveformStyleStrategy style) => _styles.IsEnabled(style);

    public IWaveformStyleStrategy Shown => _shown;

    public IWaveformStyleStrategy Chosen => _chosen;

    public void Preview(IWaveformStyleStrategy style)
    {
        if (ReferenceEquals(_shown, style)) return;
        _shown = style;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Shown)));
    }

    public void Choose(IWaveformStyleStrategy style)
    {
        if (!_styles.IsEnabled(style)) return;
        Preview(style);
        if (ReferenceEquals(_chosen, style)) return;
        _chosen = style;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Chosen)));
        _sender.Send(new ChooseWaveformStyle(style.Id, new Origin(InterfaceIds.MainUI, "waveform-style", "choose")));
    }

    public void Restore(string savedId)
    {
        var style = _styles.EnabledById(savedId);
        if (!ReferenceEquals(_chosen, style))
        {
            _chosen = style;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Chosen)));
        }
        Preview(style);
    }
}
