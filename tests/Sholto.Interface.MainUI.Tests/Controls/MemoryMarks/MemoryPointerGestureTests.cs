using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.MemoryMarks;

namespace Sholto.Interface.MainUI.Tests.Controls.MemoryMarks;

/// <summary>Press, move and release on a memory mark: a click calls, a drag previews then commits once, a handle
/// drag resizes the running loop as it moves, a right press asks for the menu.</summary>
public class MemoryPointerGestureTests
{
    private readonly MemoryPointerGesture _gesture = new();
    private readonly List<int> _clicked = [];
    private readonly List<(int Id, double Start, double? End, bool Snap)> _dragged = [];
    private readonly List<(LoopEdge Edge, double Sec)> _edges = [];
    private readonly List<int> _menus = [];

    private readonly MemoryPoint[] _points =
    [
        new(1, 10.0, null, CueColour.Red, null, false),
        new(2, 20.0, 24.0, CueColour.Orange, null, false),
    ];

    public MemoryPointerGestureTests()
    {
        _gesture.Clicked += id => _clicked.Add(id);
        _gesture.Dragged += (id, s, e, snap) => _dragged.Add((id, s, e, snap));
        _gesture.LoopEdgeDragged += (edge, sec) => _edges.Add((edge, sec));
        _gesture.ContextRequested += id => _menus.Add(id);
    }

    private MemoryHit Hit(MemoryHitKind kind, int id) => new(kind, id, LoopEdge.None);

    [Fact]
    public void Press_and_release_without_moving_calls_the_point()
    {
        Assert.True(_gesture.Press(Hit(MemoryHitKind.MemoryCue, 1), _points, 100, 10.0, rightButton: false));
        _gesture.Move(102, 10.04);
        _gesture.Release(102, 10.04, snap: true);

        Assert.Equal([1], _clicked);
        Assert.Empty(_dragged);
        Assert.False(_gesture.IsActive);
    }

    [Fact]
    public void A_press_on_nothing_is_not_taken()
    {
        Assert.False(_gesture.Press(default, _points, 100, 10.0, rightButton: false));
        Assert.False(_gesture.Press(Hit(MemoryHitKind.MemoryCue, 99), _points, 100, 10.0, rightButton: false));
    }

    [Fact]
    public void Dragging_a_cue_moves_it_by_the_distance_dragged_and_commits_once()
    {
        _gesture.Press(Hit(MemoryHitKind.MemoryCue, 1), _points, 100, 10.2, rightButton: false);
        _gesture.Move(150, 11.2);

        Assert.Equal(11.0, _gesture.Preview!.Value.StartSec, 9);
        Assert.Equal(11.0, _gesture.WithPreview(_points)![0].StartSec, 9);
        Assert.Empty(_dragged);

        _gesture.Release(200, 12.2, snap: false);

        var drag = Assert.Single(_dragged);
        Assert.Equal(1, drag.Id);
        Assert.Equal(12.0, drag.Start, 9);
        Assert.Null(drag.End);
        Assert.False(drag.Snap);
        Assert.Empty(_clicked);
        Assert.Same(_points, _gesture.WithPreview(_points));
    }

    [Fact]
    public void Dragging_a_saved_loop_end_moves_only_that_end_and_never_past_the_other()
    {
        _gesture.Press(Hit(MemoryHitKind.SavedLoopEnd, 2), _points, 400, 24.0, rightButton: false);
        _gesture.Release(500, 26.0, snap: true);
        Assert.Equal((2, 20.0, (double?)26.0, true), Assert.Single(_dragged));

        _dragged.Clear();
        _gesture.Press(Hit(MemoryHitKind.SavedLoopStart, 2), _points, 300, 20.0, rightButton: false);
        _gesture.Release(600, 30.0, snap: true);
        var drag = Assert.Single(_dragged);
        Assert.True(drag.Start < drag.End);
        Assert.Equal(24.0, drag.End);
    }

    [Fact]
    public void Dragging_a_saved_loops_middle_moves_it_whole()
    {
        _gesture.Press(Hit(MemoryHitKind.SavedLoop, 2), _points, 300, 21.0, rightButton: false);
        _gesture.Release(250, 19.0, snap: true);

        Assert.Equal((2, 18.0, (double?)22.0, true), Assert.Single(_dragged));
    }

    [Fact]
    public void Dragging_a_running_loop_handle_moves_that_edge_as_it_goes()
    {
        _gesture.Press(new MemoryHit(MemoryHitKind.LoopHandle, 0, LoopEdge.Out), _points, 300, 30.0, rightButton: false);
        _gesture.Move(301, 30.05);   // under the threshold: nothing yet
        _gesture.Move(320, 31.0);
        _gesture.Move(340, 32.0);
        _gesture.Release(340, 32.0, snap: true);

        Assert.Equal([(LoopEdge.Out, 31.0), (LoopEdge.Out, 32.0)], _edges);
        Assert.Empty(_clicked);
        Assert.Empty(_dragged);
    }

    [Fact]
    public void A_right_press_on_a_point_asks_for_its_menu_and_ends_there()
    {
        Assert.True(_gesture.Press(Hit(MemoryHitKind.SavedLoop, 2), _points, 300, 21.0, rightButton: true));

        Assert.Equal([2], _menus);
        Assert.False(_gesture.IsActive);
        Assert.False(_gesture.Press(new MemoryHit(MemoryHitKind.LoopHandle, 0, LoopEdge.In), _points, 300, 21.0, rightButton: true));
    }

    [Fact]
    public void Cancel_drops_the_drag_without_committing()
    {
        _gesture.Press(Hit(MemoryHitKind.MemoryCue, 1), _points, 100, 10.0, rightButton: false);
        _gesture.Move(200, 12.0);
        _gesture.Cancel();
        _gesture.Release(200, 12.0, snap: true);

        Assert.Empty(_dragged);
        Assert.Null(_gesture.Preview);
    }
}
