using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.MemoryMarks;

namespace Sholto.Interface.MainUI.Tests.Controls.MemoryMarks;

/// <summary>Finding the memory mark under the mouse: within 6 px and not at 7, handles before flags, saved-loop
/// ends before their middle, and the minimap's glyphs.</summary>
public class MemoryHitTesterTests
{
    private const double Height = 200;
    private const double MidY = Height / 2;
    private const double FlagY = MemoryMarkMetrics.FlagTop + 5;
    private const double BracketY = MemoryMarkMetrics.BracketTop + 3;

    private readonly MemoryHitTester _tester = new(new MinimapGeometry());

    private MemoryMark Cue(int id, float x) => new(MemoryMarkKind.MemoryCue, id, x, x, CueColour.Red, null, false, false);

    private MemoryMark Loop(int id, float x0, float x1) => new(MemoryMarkKind.SavedLoop, id, x0, x1, CueColour.Orange, null, false, false);

    [Fact]
    public void Finds_a_flag_within_6_px_and_not_at_7()
    {
        MemoryMark[] marks = [Cue(1, 300)];

        Assert.Equal(new MemoryHit(MemoryHitKind.MemoryCue, 1, LoopEdge.None), _tester.Waveform(marks, null, null, 294, FlagY, Height));
        Assert.False(_tester.Waveform(marks, null, null, 293, FlagY, Height).IsHit);
        // The flag reaches right of its line: its far edge is the edge that counts there.
        Assert.True(_tester.Waveform(marks, null, null, 300 + MemoryMarkMetrics.FlagWidth + 6, FlagY, Height).IsHit);
        Assert.False(_tester.Waveform(marks, null, null, 300 + MemoryMarkMetrics.FlagWidth + 7, FlagY, Height).IsHit);
    }

    [Fact]
    public void Below_the_flag_only_the_line_counts()
    {
        MemoryMark[] marks = [Cue(1, 300)];

        Assert.True(_tester.Waveform(marks, null, null, 306, MidY, Height).IsHit);
        Assert.False(_tester.Waveform(marks, null, null, 307, MidY, Height).IsHit);
        Assert.False(_tester.Waveform(marks, null, null, 300 + MemoryMarkMetrics.FlagWidth, MidY, Height).IsHit);
    }

    [Fact]
    public void Prefers_a_loop_handle_over_a_flag_at_the_same_x()
    {
        MemoryMark[] marks = [Cue(1, 300)];

        var hit = _tester.Waveform(marks, 300, 500, 301, MidY, Height);

        Assert.Equal(new MemoryHit(MemoryHitKind.LoopHandle, 0, LoopEdge.In), hit);
        Assert.Equal(LoopEdge.Out, _tester.Waveform(marks, 300, 500, 497, MidY, Height).Edge);
    }

    [Fact]
    public void A_loop_handle_is_only_grabbed_beside_the_handle_not_at_the_top()
    {
        Assert.False(_tester.Waveform([], 300, 500, 300, 2, Height).IsHit);
    }

    [Fact]
    public void A_saved_loop_bracket_gives_its_ends_then_its_middle()
    {
        MemoryMark[] marks = [Loop(5, 100, 300)];

        Assert.Equal(MemoryHitKind.SavedLoopStart, _tester.Waveform(marks, null, null, 104, BracketY, Height).Kind);
        Assert.Equal(MemoryHitKind.SavedLoopEnd, _tester.Waveform(marks, null, null, 297, BracketY, Height).Kind);
        Assert.Equal(new MemoryHit(MemoryHitKind.SavedLoop, 5, LoopEdge.None), _tester.Waveform(marks, null, null, 200, BracketY, Height));
        Assert.False(_tester.Waveform(marks, null, null, 200, MidY, Height).IsHit);
    }

    [Fact]
    public void A_flag_inside_a_saved_loop_wins_over_the_loops_middle()
    {
        MemoryMark[] marks = [Loop(5, 100, 300), Cue(1, 200)];

        Assert.Equal(1, _tester.Waveform(marks, null, null, 202, MemoryMarkMetrics.FlagTop, Height).Id);
    }

    [Fact]
    public void Hot_cues_and_the_pending_loop_in_are_not_grabbed()
    {
        MemoryMark[] marks =
        [
            new(MemoryMarkKind.HotCue, 0, 300, 300, CueColour.Green, "1", false, false),
            new(MemoryMarkKind.PendingLoopIn, 0, 400, 400, default, null, false, false),
        ];

        Assert.False(_tester.Waveform(marks, null, null, 300, MidY, Height).IsHit);
        Assert.False(_tester.Waveform(marks, null, null, 400, MidY, Height).IsHit);
    }

    [Fact]
    public void Minimap_finds_a_cue_triangle_on_the_top_edge_and_a_loop_bar_on_the_bottom()
    {
        // 100 s on 1000 px: 10 px a second.
        MemoryPoint[] points =
        [
            new(1, 20.0, null, CueColour.Red, null, false),   // x = 200
            new(2, 50.0, 60.0, CueColour.Orange, null, false), // x = 500..600
        ];

        Assert.Equal(1, _tester.Minimap(points, 100, 1000, 64, 206, 2).Id);
        Assert.False(_tester.Minimap(points, 100, 1000, 64, 207, 2).IsHit);
        Assert.False(_tester.Minimap(points, 100, 1000, 64, 200, 32).IsHit);
        Assert.Equal(new MemoryHit(MemoryHitKind.SavedLoop, 2, LoopEdge.None), _tester.Minimap(points, 100, 1000, 64, 550, 63));
        Assert.False(_tester.Minimap(points, 100, 1000, 64, 550, 2).IsHit);
    }
}
