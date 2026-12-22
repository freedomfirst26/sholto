using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.Interface.MainUI.ViewModels.MemoryPanel;

/// <summary>One row of the memory panel: a memory cue or a saved loop as the App last described it, plus the row's
/// own presentation state (renaming, picking a colour). Every change is a command; the row changes when the App
/// answers with a new list. The same row is kept for the same point id while the panel lives.</summary>
public sealed class MemoryRowViewModel(IMemoryCommands commands) : INotifyPropertyChanged
{
    private readonly IMemoryCommands _commands = commands;

    private MemoryPoint _point;
    private string _position = "";
    private double? _lengthBeats;
    private bool _isRunning;
    private bool _isRenaming;
    private string _editName = "";
    private bool _isPickingColour;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Takes the App's latest view of the point. <paramref name="position"/> is "bar.beat";
    /// <paramref name="lengthBeats"/> a saved loop's length in grid beats (null for a memory cue or with no grid).</summary>
    public void Update(MemoryPoint point, string position, double? lengthBeats, bool isRunning)
    {
        var old = _point;
        _point = point;
        if (old.Id != point.Id) Notify(nameof(Id));
        if (old.Colour != point.Colour) Notify(nameof(Colour));
        if (old.IsLoop != point.IsLoop) { Notify(nameof(IsLoop)); Notify(nameof(IsCue)); }
        if (old.Name != point.Name) { Notify(nameof(Name)); Notify(nameof(DisplayName)); }
        if (old.IsActiveLoop != point.IsActiveLoop) Notify(nameof(IsActive));
        Notify(nameof(Point));
        Set(ref _position, position, nameof(Position));
        if (_lengthBeats != lengthBeats)
        {
            _lengthBeats = lengthBeats;
            Notify(nameof(LengthBeats));
            Notify(nameof(LengthDisplay));
            Notify(nameof(HasLength));
        }
        Set(ref _isRunning, isRunning, nameof(IsRunning));
    }

    public MemoryPoint Point => _point;
    public int Id => _point.Id;
    public CueColour Colour => _point.Colour;
    public bool IsLoop => _point.IsLoop;
    public bool IsCue => !_point.IsLoop;

    /// <summary>The point's name, or null when unnamed.</summary>
    public string? Name => _point.Name;

    /// <summary>The name as shown (empty when unnamed).</summary>
    public string DisplayName => _point.Name ?? "";

    /// <summary>Where the point starts, "bar.beat", 1-based from the first downbeat.</summary>
    public string Position => _position;

    /// <summary>A saved loop's length in grid beats; null for a memory cue or a track with no grid.</summary>
    public double? LengthBeats => _lengthBeats;

    public bool HasLength => _lengthBeats is not null;

    /// <summary>The loop length as shown: whole beats as "8", else to two decimals ("7.5").</summary>
    public string LengthDisplay => _lengthBeats is not double b ? ""
        : Math.Abs(b - Math.Round(b)) < 0.01 ? Math.Round(b).ToString(System.Globalization.CultureInfo.InvariantCulture)
        : b.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The track's active loop (a saved loop that engages by itself when playback reaches it).</summary>
    public bool IsActive => _point.IsActiveLoop;

    /// <summary>The saved loop playing as the running loop now.</summary>
    public bool IsRunning => _isRunning;

    /// <summary>The name box is open.</summary>
    public bool IsRenaming => _isRenaming;

    /// <summary>The text in the name box while renaming.</summary>
    public string EditName
    {
        get => _editName;
        set => Set(ref _editName, value ?? "", nameof(EditName));
    }

    /// <summary>The eight colour swatches are showing.</summary>
    public bool IsPickingColour => _isPickingColour;

    /// <summary>Click the row: call the point.</summary>
    public void Call() => _commands.Call(_point.Id, "click");

    /// <summary>Set the name (blank clears it). Sends nothing when the name would not change.</summary>
    public void Rename(string? name)
    {
        var trimmed = name?.Trim();
        var newName = string.IsNullOrEmpty(trimmed) ? null : trimmed;
        if (newName == _point.Name) return;
        _commands.Update(_point with { Name = newName }, "rename");
    }

    /// <summary>Double-click the name: open the name box with the current name.</summary>
    public void BeginRename()
    {
        EditName = _point.Name ?? "";
        Set(ref _isRenaming, true, nameof(IsRenaming));
    }

    /// <summary>Enter or leaving the box: save the typed name and close the box.</summary>
    public void CommitRename()
    {
        if (!_isRenaming) return;
        Set(ref _isRenaming, false, nameof(IsRenaming));
        Rename(_editName);
    }

    /// <summary>Esc in the box: close it, keep the old name.</summary>
    public void CancelRename() => Set(ref _isRenaming, false, nameof(IsRenaming));

    /// <summary>Click the colour dot: show or hide the eight swatches.</summary>
    public void ToggleColourPicker() => Set(ref _isPickingColour, !_isPickingColour, nameof(IsPickingColour));

    /// <summary>Pick a swatch: recolour the point and hide the swatches.</summary>
    public void SetColour(CueColour colour)
    {
        Set(ref _isPickingColour, false, nameof(IsPickingColour));
        if (colour == _point.Colour) return;
        _commands.Update(_point with { Colour = colour }, "colour");
    }

    /// <summary>The star: make this saved loop the track's active loop, or stop it being one. Memory cues have none.</summary>
    public void ToggleActive()
    {
        if (!_point.IsLoop) return;
        _commands.Update(_point with { IsActiveLoop = !_point.IsActiveLoop }, "active");
    }

    /// <summary>The ×: delete the point.</summary>
    public void Delete() => _commands.Delete(_point.Id, "delete");

    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
