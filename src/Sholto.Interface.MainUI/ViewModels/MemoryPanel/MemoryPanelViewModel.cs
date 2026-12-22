using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Sholto.Data.Cues;
using Sholto.Data.Loops;

namespace Sholto.Interface.MainUI.ViewModels.MemoryPanel;

/// <summary>One deck's memory panel (it slides over the disc like the tune editor) and the memory chip that opens
/// it: one row per memory cue and saved loop, sorted by start, and the actions the waveform and minimap forward
/// (call, move, resize the running loop). Whether it is open is presentation state, kept here; the points are the
/// App's, set by the deck view model from <see cref="DeckMemoryChanged"/>.</summary>
public sealed class MemoryPanelViewModel(IMemoryCommands commands) : INotifyPropertyChanged
{
    private const int BeatsPerBar = 4;
    // A position this close below a beat line counts as on it (float noise in seconds → beats).
    private const double BeatEpsilon = 1e-6;

    private readonly IMemoryCommands _commands = commands;
    private readonly Dictionary<int, MemoryRowViewModel> _rowsById = [];

    private MemoryPoint[] _points = [];
    private int? _runningId;
    private double _firstDownbeatSec;
    private double _barPeriodSec;
    private bool _isOpen;
    private int _cueCount;
    private int _loopCount;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>A row's name box has opened (the view focuses it).</summary>
    public event Action<MemoryRowViewModel>? RenameStarted;

    /// <summary>One row per point, sorted by start.</summary>
    public ObservableCollection<MemoryRowViewModel> Rows { get; } = [];

    public bool IsOpen => _isOpen;

    /// <summary>How many memory cues the track has (the chip's pin count).</summary>
    public int CueCount => _cueCount;

    /// <summary>How many saved loops the track has (the chip's loop count).</summary>
    public int LoopCount => _loopCount;

    public bool IsEmpty => _points.Length == 0;

    /// <summary>The chip: open the panel, or close it if it is open.</summary>
    public void Toggle() => SetOpen(!_isOpen);

    public void Open() => SetOpen(true);

    /// <summary>Esc, a click on the backdrop, or the panel's ×.</summary>
    public void Close() => SetOpen(false);

    /// <summary>The App's list for this deck (sorted by start).</summary>
    public void SetPoints(MemoryPoint[] points)
    {
        _points = points;
        var cues = 0;
        foreach (var p in points) if (!p.IsLoop) cues++;
        SetCount(ref _cueCount, cues, nameof(CueCount));
        SetCount(ref _loopCount, points.Length - cues, nameof(LoopCount));
        Notify(nameof(IsEmpty));
        Rebuild();
    }

    /// <summary>The saved loop playing as the running loop, or null.</summary>
    public void SetRunning(int? id)
    {
        if (id == _runningId) return;
        _runningId = id;
        Rebuild();
    }

    /// <summary>The deck's bar grid, for the rows' "bar.beat" and loop lengths.</summary>
    public void SetGrid(double firstDownbeatSec, double barPeriodSec)
    {
        if (firstDownbeatSec == _firstDownbeatSec && barPeriodSec == _barPeriodSec) return;
        _firstDownbeatSec = firstDownbeatSec;
        _barPeriodSec = barPeriodSec;
        Rebuild();
    }

    /// <summary>The row of a point, or null when the point is not in the list.</summary>
    public MemoryRowViewModel? RowFor(int id) => _rowsById.GetValueOrDefault(id);

    /// <summary>A click on a flag, bracket, triangle or bar: call the point.</summary>
    public void Call(int id) => _commands.Call(id, "click");

    /// <summary>A flag or bracket dragged and let go: move the point to its new start (and end, for a saved loop).
    /// <paramref name="snap"/> is false while Alt is held; the bus command carries no snap choice, so the App's
    /// own snap setting decides.</summary>
    public void Move(int id, double startSec, double? endSec, bool snap)
    {
        if (RowFor(id) is not { } row) return;
        var point = row.Point;
        var moved = point with { StartSec = startSec, EndSec = point.IsLoop ? endSec ?? point.EndSec : null };
        if (moved == point) return;
        _commands.Update(moved, "drag");
    }

    /// <summary>A running-loop handle dragged: move that edge.</summary>
    public void MoveLoopEdge(LoopEdge edge, double sec) => _commands.MoveLoopEdge(edge, sec, "drag");

    /// <summary>Rename from a flag's menu: open the panel with that row's name box open.</summary>
    public void BeginRename(int id)
    {
        if (RowFor(id) is not { } row) return;
        Open();
        row.BeginRename();
        RenameStarted?.Invoke(row);
    }

    /// <summary>"bar.beat" of a time, 1-based from the first downbeat (4 beats a bar); "m:ss" with no grid.</summary>
    public string PositionOf(double sec)
    {
        if (_barPeriodSec <= 0)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, sec));
            return string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");
        }
        double beatSec = _barPeriodSec / BeatsPerBar;
        long beats = (long)Math.Floor((sec - _firstDownbeatSec) / beatSec + BeatEpsilon);
        long bar = (long)Math.Floor((double)beats / BeatsPerBar);
        long beat = beats - bar * BeatsPerBar;
        return string.Create(CultureInfo.InvariantCulture, $"{bar + 1}.{beat + 1}");
    }

    private double? LengthBeatsOf(MemoryPoint p) =>
        p.EndSec is double end && _barPeriodSec > 0 ? (end - p.StartSec) / (_barPeriodSec / BeatsPerBar) : null;

    private void Rebuild()
    {
        var live = new HashSet<int>();
        var ordered = new List<MemoryRowViewModel>(_points.Length);
        foreach (var p in _points)
        {
            live.Add(p.Id);
            if (!_rowsById.TryGetValue(p.Id, out var row))
                _rowsById[p.Id] = row = new MemoryRowViewModel(_commands);
            row.Update(p, PositionOf(p.StartSec), LengthBeatsOf(p), p.IsLoop && p.Id == _runningId);
            ordered.Add(row);
        }
        foreach (var id in _rowsById.Keys.Where(id => !live.Contains(id)).ToList()) _rowsById.Remove(id);

        if (ordered.SequenceEqual(Rows)) return;
        Rows.Clear();
        foreach (var row in ordered) Rows.Add(row);
    }

    private void SetOpen(bool open)
    {
        if (open == _isOpen) return;
        _isOpen = open;
        Notify(nameof(IsOpen));
    }

    private void SetCount(ref int field, int value, string name)
    {
        if (field == value) return;
        field = value;
        Notify(name);
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
