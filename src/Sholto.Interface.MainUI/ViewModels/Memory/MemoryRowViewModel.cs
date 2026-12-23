using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.ViewModels.Memory;

/// <summary>One row of the slide-out's memory side: a memory cue or a saved loop as the App last described it, and its
/// edit popover. Every change is a command; the row changes when the App answers with a new list. The same row is kept
/// for the same point id while the list lives.</summary>
public sealed class MemoryRowViewModel(IMemoryCommands commands) : CueEditViewModel
{
    private readonly IMemoryCommands _commands = commands;

    private MemoryPoint _point;
    private string _position = "";
    private double? _lengthBeats;
    private bool _isRunning;

    public override int MaxNameLength => 64;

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

    /// <summary>Click the bar number: go there (a saved loop also switches on).</summary>
    public void Call() => _commands.Call(_point.Id, "click");

    /// <summary>Click the row: open the popover with its name and colours.</summary>
    public void BeginEdit() => Open(_point.Name, _point.Colour);

    /// <summary>Recolour the point (the waveform's right-click menu).</summary>
    public void SetColour(CueColour colour) => Apply(colour, _point.Name ?? "");

    protected override void Apply(CueColour colour, string name)
    {
        var trimmed = name.Trim();
        var edited = _point with { Colour = colour, Name = trimmed.Length == 0 ? null : trimmed };
        if (edited != _point) _commands.Update(edited, "edit");
    }

    /// <summary>The star: make this saved loop the track's active loop, or stop it being one. Memory cues have none.</summary>
    public void ToggleActive()
    {
        if (!_point.IsLoop) return;
        _commands.Update(_point with { IsActiveLoop = !_point.IsActiveLoop }, "active");
    }

    /// <summary>The ×: delete the point.</summary>
    public void Delete()
    {
        _commands.Delete(_point.Id, "delete");
        Close();
    }
}
