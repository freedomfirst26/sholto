using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>One deck's column in the transition editor: which stems the transition leaves alone. A stem that is not lit
/// leaves during the transition on the outgoing deck, and arrives during it on the incoming one. The values are the
/// editor's draft until Apply.</summary>
public sealed class TransitionColumnViewModel(bool isIncoming) : INotifyPropertyChanged
{
    private readonly bool _isIncoming = isIncoming;
    private TransitionDeckSettings _values = new(true, true, true);
    private TransitionStemMove _stemMove;
    private bool _stemsAvailable;
    private bool _isEnabled;
    private bool _isDeck2;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TransitionDeckSettings Values => _values;

    public bool Drums { get => _values.Drums; set => Set(_values with { Drums = value }); }
    public bool Vocals { get => _values.Vocals; set => Set(_values with { Vocals = value }); }
    public bool Instrumental { get => _values.Instrumental; set => Set(_values with { Instrumental = value }); }

    /// <summary>What happens to a stem that is not lit, in words.</summary>
    public string Hint => (_isIncoming, _stemMove) switch
    {
        (false, TransitionStemMove.Switch) => "Unlit stems go off at IN",
        (false, _) => "Unlit stems fade out by OUT",
        (true, TransitionStemMove.Switch) => "Unlit stems come on at OUT",
        (true, _) => "Unlit stems fade in by OUT",
    };

    /// <summary>This column's deck has its stems; until then the stem chips do nothing.</summary>
    public bool StemsAvailable { get => _stemsAvailable; internal set => Set(ref _stemsAvailable, value); }

    /// <summary>False once the transition is past its line.</summary>
    public bool IsEnabled { get => _isEnabled; internal set => Set(ref _isEnabled, value); }

    /// <summary>The column's deck is deck 2: the heading wears that deck's colour.</summary>
    public bool IsDeck2 { get => _isDeck2; internal set => Set(ref _isDeck2, value); }

    internal TransitionStemMove StemMove
    {
        set
        {
            if (_stemMove == value) return;
            _stemMove = value;
            Notify(nameof(Hint));
        }
    }

    internal void Load(TransitionDeckSettings values) => Set(values);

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
