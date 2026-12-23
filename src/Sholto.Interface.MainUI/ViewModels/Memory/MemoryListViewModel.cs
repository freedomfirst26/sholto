using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Sholto.Data.Cues;
using Sholto.Data.Loops;

namespace Sholto.Interface.MainUI.ViewModels.Memory;

/// <summary>One deck's memory cues and saved loops: one row each, sorted by start, shown on the memory side of the
/// deck's slide-out, and the actions the waveform and minimap forward (call, move, resize the running loop). The
/// points are the App's, set by the deck view model from <see cref="DeckMemoryChanged"/>.</summary>
public sealed class MemoryListViewModel(IMemoryCommands commands) : INotifyPropertyChanged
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

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The App sent the deck's list, with this many points (also when nothing in it changed).</summary>
    public event Action<int>? PointsArrived;

    /// <summary>One row per point, sorted by start.</summary>
    public ObservableCollection<MemoryRowViewModel> Rows { get; } = [];

    /// <summary>How many memory cues and saved loops the track has.</summary>
    public int Count => _points.Length;

    public bool IsEmpty => _points.Length == 0;

    /// <summary>The App's list for this deck (sorted by start).</summary>
    public void SetPoints(MemoryPoint[] points)
    {
        var changed = points.Length != _points.Length;
        _points = points;
        if (changed)
        {
            Notify(nameof(Count));
            Notify(nameof(IsEmpty));
        }
        Rebuild();
        PointsArrived?.Invoke(points.Length);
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
        foreach (var id in _rowsById.Keys.Where(id => !live.Contains(id)).ToList())
        {
            _rowsById[id].Close();
            _rowsById.Remove(id);
        }

        // Only what moved: a row being edited keeps its place on screen, and its popover, when another point changes.
        for (var i = Rows.Count - 1; i >= 0; i--)
            if (!live.Contains(Rows[i].Id)) Rows.RemoveAt(i);
        for (var i = 0; i < ordered.Count; i++)
        {
            if (i < Rows.Count && ReferenceEquals(Rows[i], ordered[i])) continue;
            var at = Rows.IndexOf(ordered[i]);
            if (at < 0) Rows.Insert(i, ordered[i]);
            else Rows.Move(at, i);
        }
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
