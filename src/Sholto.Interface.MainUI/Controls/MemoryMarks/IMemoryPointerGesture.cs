using Sholto.Data.Cues;
using Sholto.Data.Loops;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>One control's mouse editing of memory points: the control feeds it presses, moves and releases, and it
/// says what was clicked or dragged.</summary>
internal interface IMemoryPointerGesture
{
    /// <summary>A memory point was clicked (pressed and let go without dragging): call it.</summary>
    event Action<int>? Clicked;

    /// <summary>A memory point was dragged and let go: its id, new start, new end (saved loops; null for a memory
    /// cue), and whether to snap (false while Alt is held).</summary>
    event Action<int, double, double?, bool>? Dragged;

    /// <summary>A running-loop handle is being dragged: the edge and where it is now, in track seconds.</summary>
    event Action<LoopEdge, double>? LoopEdgeDragged;

    /// <summary>A memory point was right-clicked: open its menu.</summary>
    event Action<int>? ContextRequested;

    /// <summary>The memory point as it is being dragged, or null when nothing is.</summary>
    MemoryPoint? Preview { get; }

    /// <summary>True from a press on a mark until it is let go or cancelled.</summary>
    bool IsActive { get; }

    /// <summary>True once the active press has moved far enough to be a drag.</summary>
    bool IsDragging { get; }

    /// <summary>A press at <paramref name="x"/> (pixels) / <paramref name="sec"/> (track seconds) on
    /// <paramref name="hit"/>. True when the press is taken (the control marks it handled and captures the mouse);
    /// false for a press on nothing, or on a point that is no longer in <paramref name="points"/>.</summary>
    bool Press(MemoryHit hit, MemoryPoint[]? points, double x, double sec, bool rightButton);

    /// <summary>The mouse moved while pressed. Does nothing until it has moved past the drag threshold.</summary>
    void Move(double x, double sec);

    /// <summary>The mouse was let go: a click calls the point, a drag commits the move.</summary>
    void Release(double x, double sec, bool snap);

    /// <summary>Drops the gesture without raising anything (capture lost, track changed).</summary>
    void Cancel();

    /// <summary>The points to draw: <paramref name="points"/> with the dragged one replaced by its preview. The
    /// copy is made once per change of either, not per frame.</summary>
    MemoryPoint[]? WithPreview(MemoryPoint[]? points);
}
