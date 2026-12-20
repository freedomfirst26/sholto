using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One memory cue or saved loop in the cue pane's list: time, name, colour dot. Rename, recolour and delete
/// are the existing memory-point commands; the row changes when the App answers with a new list.</summary>
public sealed class CueMemoryRowViewModel(IMemoryCommands commands, CueTimeText time) : INotifyPropertyChanged
{
    private readonly IMemoryCommands _commands = commands;
    private readonly CueTimeText _time = time;

    private MemoryPoint _point;
    private string _editName = "";
    private bool _isPickingColour;

    public event PropertyChangedEventHandler? PropertyChanged;

    public MemoryPoint Point => _point;
    public int Id => _point.Id;
    public CueColour Colour => _point.Colour;
    public bool IsLoop => _point.IsLoop;
    public bool IsCue => !_point.IsLoop;
    public string TimeText => _time.Of(_point.StartSec);

    /// <summary>A saved loop's span, "0:32 – 0:40"; empty for a memory cue.</summary>
    public string SpanText => _point.EndSec is { } end ? $"{_time.Of(_point.StartSec)} – {_time.Of(end)}" : "";

    public string EditName
    {
        get => _editName;
        set => Set(ref _editName, value ?? "", nameof(EditName));
    }

    public bool IsPickingColour => _isPickingColour;

    public void Update(MemoryPoint point)
    {
        _point = point;
        _editName = point.Name ?? "";
        foreach (var name in (string[])[nameof(Id), nameof(Colour), nameof(IsLoop), nameof(IsCue), nameof(TimeText), nameof(SpanText), nameof(EditName)])
            Notify(name);
    }

    /// <summary>Enter or leaving the name box: rename (blank clears the name); nothing is sent when unchanged.</summary>
    public void CommitName()
    {
        var trimmed = _editName.Trim();
        var name = trimmed.Length == 0 ? null : trimmed;
        if (name == _point.Name) return;
        _commands.Update(_point with { Name = name }, "rename");
    }

    public void ToggleColourPicker() => Set(ref _isPickingColour, !_isPickingColour, nameof(IsPickingColour));

    public void SetColour(CueColour colour)
    {
        Set(ref _isPickingColour, false, nameof(IsPickingColour));
        if (colour != _point.Colour) _commands.Update(_point with { Colour = colour }, "colour");
    }

    public void Delete() => _commands.Delete(_point.Id, "delete");

    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
