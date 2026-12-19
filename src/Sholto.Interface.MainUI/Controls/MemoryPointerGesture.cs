using Sholto.Data;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>One control's mouse editing of memory points, apart from where the marks are (the control hit-tests
/// with <see cref="IMemoryHitTester"/> and maps x to seconds itself). A left press on a mark starts a gesture: let
/// go without moving <see cref="MemoryMarkMetrics.DragThreshold"/> pixels and it is a click (a memory point is
/// called); move further and it is a drag. A dragged memory point follows the mouse by the distance moved (so
/// grabbing a flag off-centre does not jump it) and is shown as <see cref="Preview"/> until it is let go, when one
/// <see cref="Dragged"/> is raised; a dragged running-loop handle raises <see cref="LoopEdgeDragged"/> as it moves.
/// A right press on a memory point raises <see cref="ContextRequested"/>. No Avalonia: the control feeds it.</summary>
internal sealed class MemoryPointerGesture
{
    // A dragged loop end stays at least this far from the other end (seconds), so the preview never turns inside out.
    private const double MinLoopSec = 0.001;
    // A running-loop edge is sent again only once it has moved this far (seconds).
    private const double EdgeResendSec = 0.001;

    private MemoryHit _hit;
    private MemoryPoint _origin;
    private double _pressX;
    private double _pressSec;
    private bool _dragging;
    private double? _lastEdgeSec;
    private MemoryPoint[]? _previewSource;
    private MemoryPoint[]? _previewPoints;

    /// <summary>A memory point was clicked (pressed and let go without dragging): call it.</summary>
    public event Action<int>? Clicked;

    /// <summary>A memory point was dragged and let go: its id, new start, new end (saved loops; null for a memory
    /// cue), and whether to snap (false while Alt is held).</summary>
    public event Action<int, double, double?, bool>? Dragged;

    /// <summary>A running-loop handle is being dragged: the edge and where it is now, in track seconds.</summary>
    public event Action<LoopEdge, double>? LoopEdgeDragged;

    /// <summary>A memory point was right-clicked: open its menu.</summary>
    public event Action<int>? ContextRequested;

    /// <summary>The memory point as it is being dragged, or null when nothing is.</summary>
    public MemoryPoint? Preview { get; private set; }

    /// <summary>True from a press on a mark until it is let go or cancelled.</summary>
    public bool IsActive => _hit.IsHit;

    /// <summary>True once the active press has moved far enough to be a drag.</summary>
    public bool IsDragging => _dragging;

    /// <summary>A press at <paramref name="x"/> (pixels) / <paramref name="sec"/> (track seconds) on
    /// <paramref name="hit"/>. True when the press is taken (the control marks it handled and captures the mouse);
    /// false for a press on nothing, or on a point that is no longer in <paramref name="points"/>.</summary>
    public bool Press(MemoryHit hit, MemoryPoint[]? points, double x, double sec, bool rightButton)
    {
        Cancel();
        if (!hit.IsHit) return false;
        MemoryPoint origin = default;
        if (hit.IsPoint)
        {
            if (!TryFind(points, hit.Id, out origin)) return false;
            if (rightButton)
            {
                ContextRequested?.Invoke(hit.Id);
                return true;
            }
        }
        else if (rightButton) return false;

        _hit = hit;
        _origin = origin;
        _pressX = x;
        _pressSec = sec;
        return true;
    }

    /// <summary>The mouse moved while pressed. Does nothing until it has moved past the drag threshold.</summary>
    public void Move(double x, double sec)
    {
        if (!IsActive) return;
        if (!_dragging && Math.Abs(x - _pressX) < MemoryMarkMetrics.DragThreshold) return;
        _dragging = true;
        if (_hit.Kind == MemoryHitKind.LoopHandle)
        {
            var edgeSec = Math.Max(0, sec);
            if (_lastEdgeSec is double last && Math.Abs(last - edgeSec) < EdgeResendSec) return;
            _lastEdgeSec = edgeSec;
            LoopEdgeDragged?.Invoke(_hit.Edge, edgeSec);
            return;
        }
        Preview = Moved(sec - _pressSec);
        _previewSource = null;
    }

    /// <summary>The mouse was let go: a click calls the point, a drag commits the move.</summary>
    public void Release(double x, double sec, bool snap)
    {
        if (!IsActive) return;
        Move(x, sec);
        var hit = _hit;
        if (!_dragging)
        {
            if (hit.IsPoint) Clicked?.Invoke(hit.Id);
        }
        else if (hit.IsPoint && Preview is { } moved)
        {
            Dragged?.Invoke(moved.Id, moved.StartSec, moved.EndSec, snap);
        }
        Cancel();
    }

    /// <summary>Drops the gesture without raising anything (capture lost, track changed).</summary>
    public void Cancel()
    {
        _hit = default;
        _dragging = false;
        _lastEdgeSec = null;
        Preview = null;
        _previewSource = null;
        _previewPoints = null;
    }

    /// <summary>The points to draw: <paramref name="points"/> with the dragged one replaced by its preview. The
    /// copy is made once per change of either, not per frame.</summary>
    public MemoryPoint[]? WithPreview(MemoryPoint[]? points)
    {
        if (Preview is not { } preview || points is null) return points;
        if (ReferenceEquals(points, _previewSource) && _previewPoints is not null) return _previewPoints;
        var copy = (MemoryPoint[])points.Clone();
        for (var i = 0; i < copy.Length; i++)
            if (copy[i].Id == preview.Id) copy[i] = preview;
        _previewSource = points;
        _previewPoints = copy;
        return copy;
    }

    private MemoryPoint Moved(double delta)
    {
        var o = _origin;
        switch (_hit.Kind)
        {
            case MemoryHitKind.MemoryCue:
                return o with { StartSec = Math.Max(0, o.StartSec + delta) };
            case MemoryHitKind.SavedLoop when o.EndSec is double end:
                var shift = Math.Max(-o.StartSec, delta);
                return o with { StartSec = o.StartSec + shift, EndSec = end + shift };
            case MemoryHitKind.SavedLoopStart when o.EndSec is double end:
                return o with { StartSec = Math.Clamp(o.StartSec + delta, 0, end - MinLoopSec) };
            case MemoryHitKind.SavedLoopEnd when o.EndSec is double end:
                return o with { EndSec = Math.Max(o.StartSec + MinLoopSec, end + delta) };
            default:
                return o;
        }
    }

    private bool TryFind(MemoryPoint[]? points, int id, out MemoryPoint point)
    {
        if (points is not null)
            foreach (var p in points)
                if (p.Id == id) { point = p; return true; }
        point = default;
        return false;
    }
}
