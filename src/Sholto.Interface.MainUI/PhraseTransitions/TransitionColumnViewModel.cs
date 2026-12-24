using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.Knob;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>One deck's column in the transition editor: which stems play and how far each EQ band is let through. The
/// values are the editor's draft until Apply.</summary>
public sealed class TransitionColumnViewModel(IKnobScale scale, bool isIncoming) : INotifyPropertyChanged
{
    private readonly bool _isIncoming = isIncoming;
    private TransitionDeckSettings _values = new(true, true, true, 1, 1, 1);
    private bool _stemsAvailable;
    private bool _isEnabled;
    private bool _isDeck2;
    private double _defaultLow = 1;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The three knobs' sweep, 0..1.</summary>
    public IKnobScale Scale { get; } = scale;

    public TransitionDeckSettings Values => _values;

    public bool Drums { get => _values.Drums; set => Set(_values with { Drums = value }); }
    public bool Vocals { get => _values.Vocals; set => Set(_values with { Vocals = value }); }
    public bool Instrumental { get => _values.Instrumental; set => Set(_values with { Instrumental = value }); }
    public double Low { get => _values.Low; set => Set(_values with { Low = value }); }
    public double Mid { get => _values.Mid; set => Set(_values with { Mid = value }); }
    public double High { get => _values.High; set => Set(_values with { High = value }); }

    /// <summary>A band turned right off is drawn in the error colour.</summary>
    public bool IsLowOff => _values.Low <= 0;
    public bool IsMidOff => _values.Mid <= 0;
    public bool IsHighOff => _values.High <= 0;

    /// <summary>The incoming bass is held back and returns at the end of the blend: the dotted arrow.</summary>
    public bool LowComesBack => _isIncoming && _values.Low < 1;

    /// <summary>What a double-click puts LOW back to.</summary>
    public double DefaultLow { get => _defaultLow; private set => Set(ref _defaultLow, value); }

    /// <summary>This column's deck has its stems; until then the stem chips do nothing.</summary>
    public bool StemsAvailable { get => _stemsAvailable; internal set => Set(ref _stemsAvailable, value); }

    /// <summary>False for a cut, and once the transition is past its line.</summary>
    public bool IsEnabled { get => _isEnabled; internal set => Set(ref _isEnabled, value); }

    /// <summary>The column's deck is deck 2: the heading wears that deck's colour.</summary>
    public bool IsDeck2 { get => _isDeck2; internal set => Set(ref _isDeck2, value); }

    internal void Load(TransitionDeckSettings values, TransitionDeckSettings defaults)
    {
        DefaultLow = defaults.Low;
        Set(values);
    }

    private void Set(TransitionDeckSettings values)
    {
        if (values == _values) return;
        _values = values;
        Notify(null);   // every value and what follows from it
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    private void Notify(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
