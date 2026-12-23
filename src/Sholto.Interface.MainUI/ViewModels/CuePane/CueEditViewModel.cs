using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>What the slide-out's edit popover binds to, shared by a hot-cue pad and a memory row: a name and one of the
/// eight colours. Edits apply as they happen (each change calls <see cref="Apply"/>); there is nothing to save.</summary>
public abstract class CueEditViewModel : INotifyPropertyChanged
{
    private bool _isEditing;
    private bool _opening;
    private string _editName = "";
    private CueColour _editColour;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The popover opened or closed (the view shows or hides it).</summary>
    public event Action<bool>? EditingChanged;

    /// <summary>The longest name the box takes, the same for every kind of cue.</summary>
    public int MaxNameLength => MemoryPoint.MaxNameLength;

    public bool IsEditing => _isEditing;

    public string EditName
    {
        get => _editName;
        set
        {
            if (_editName == (value ?? "")) return;
            _editName = value ?? "";
            Notify(); Notify(nameof(HasEditName));
            Changed();
        }
    }

    /// <summary>The name box has text (the clear X shows).</summary>
    public bool HasEditName => _editName.Length > 0;

    /// <summary>The clear X: empty the name box (and so the name).</summary>
    public void ClearName() => EditName = "";

    public CueColour EditColour => _editColour;

    public void PickColour(CueColour colour)
    {
        if (_editColour == colour) return;
        _editColour = colour;
        Notify(nameof(EditColour));
        Changed();
    }

    /// <summary>Enter: the edits are already applied; close.</summary>
    public void Save() => Close();

    /// <summary>Esc, a click away, or after save and delete.</summary>
    public void Close()
    {
        if (!_isEditing) return;
        Set(ref _isEditing, false, nameof(IsEditing));
        EditingChanged?.Invoke(false);
    }

    /// <summary>Opens the popover on the current name and colour.</summary>
    protected void Open(string? name, CueColour colour)
    {
        _opening = true;
        EditName = name ?? "";
        PickColour(colour);
        _opening = false;
        Set(ref _isEditing, true, nameof(IsEditing));
        EditingChanged?.Invoke(true);
    }

    /// <summary>Asks the App for the edited name and colour; sends nothing when neither differs from what it has.</summary>
    protected abstract void Apply(CueColour colour, string name);

    protected void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    protected void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private void Changed()
    {
        if (!_opening) Apply(_editColour, _editName);
    }
}
