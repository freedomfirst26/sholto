using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>The menu of saved sets under the open set's name.</summary>
public sealed class SetPickerViewModel : INotifyPropertyChanged
{
    private IReadOnlyList<SetPickerRow> _sets = [];
    private bool _isOpen;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The DJ picked this set.</summary>
    public event Action<Guid>? Chosen;

    /// <summary>Every set, newest edit first.</summary>
    public IReadOnlyList<SetPickerRow> Sets => _sets;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            Notify();
        }
    }

    public void Show(IReadOnlyList<SetListSummary> sets, Guid current)
    {
        _sets = sets.Select(set => new SetPickerRow(set, set.Id == current)).ToArray();
        Notify(nameof(Sets));
    }

    public void Choose(Guid id)
    {
        IsOpen = false;
        Chosen?.Invoke(id);
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
