using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.WaveformStyles;
using Sholto.TestSupport.Allocation;
using SkiaSharp;
using Sholto.Interface.MainUI.Controls.MemoryMarks;

namespace Sholto.Interface.MainUI.Tests.Controls.MemoryMarks;

/// <summary>The waveform's memory painter: where each memory cue, saved loop, hot cue and the pending loop-in
/// lands for a given scroll, which ones are left out, which colour each is drawn in, and that drawing puts the
/// colours where the layout says.</summary>
public class WaveformMemoryPainterTests
{
    // 800 px wide, the playhead (centre) at 10 s, 50 px per second: x = (sec - 10) * 50 + 400.
    private const float Width = 800;
    private const double Centre = 10.0;
    private const double PxPerSec = 50.0;

    private readonly WaveformMemoryPainter _painter = new();
    private readonly SKColor[] _cues;

    public WaveformMemoryPainterTests() => _cues = new WaveformPaletteSync().CueColours(new TestWaveformPalette().Create());

    private WaveformMemoryLayer Layer(MemoryPoint[]? points = null, HotCue[]? hotCues = null, double? pendingIn = null,
        double? loopStart = null, double? loopEnd = null, int? running = null) =>
        new(points, hotCues, pendingIn, loopStart, loopEnd, running, _cues, SKColors.Lime.WithAlpha(0x40), SKColors.Black, SKColors.Black);

    [Fact]
    public void One_flag_per_visible_memory_cue_at_its_x()
    {
        var marks = _painter.Layout(Layer(points:
        [
            new MemoryPoint(1, 4.0, null, CueColour.Red, null, false),     // x = 100
            new MemoryPoint(2, 12.0, null, CueColour.Blue, "Drop", false), // x = 500
            new MemoryPoint(3, 30.0, null, CueColour.Red, null, false),    // x = 1400: off screen
        ]), Width, Centre, PxPerSec);

        Assert.Equal(2, marks.Count);
        Assert.All(marks, m => Assert.Equal(MemoryMarkKind.MemoryCue, m.Kind));
        Assert.Equal(1, marks[0].Id);
        Assert.Equal(100f, marks[0].X, 3);
        Assert.Equal(2, marks[1].Id);
        Assert.Equal(500f, marks[1].X, 3);
        Assert.Equal("Drop", marks[1].Label);
        Assert.Equal(CueColour.Blue, marks[1].Colour);
    }

    [Fact]
    public void A_named_cue_just_left_of_the_screen_stays_so_its_name_shows_an_unnamed_one_does_not()
    {
        var marks = _painter.Layout(Layer(points:
        [
            new MemoryPoint(1, 1.0, null, CueColour.Red, null, false),    // x = -50
            new MemoryPoint(2, 1.0, null, CueColour.Red, "Intro", false), // x = -50
        ]), Width, Centre, PxPerSec);

        Assert.Equal(2, Assert.Single(marks).Id);
    }

    [Fact]
    public void A_scroll_moves_every_mark_by_the_same_pixels()
    {
        var layer = Layer(points: [new MemoryPoint(1, 12.0, null, CueColour.Red, null, false)], hotCues: [new HotCue(0, 11.0, CueColour.Pink)]);

        var before = _painter.Layout(layer, Width, Centre, PxPerSec).Select(m => m.X).ToArray();
        var after = _painter.Layout(layer, Width, Centre + 1.0, PxPerSec).Select(m => m.X).ToArray();

        Assert.Equal(before[0] - 50f, after[0], 3);
        Assert.Equal(before[1] - 50f, after[1], 3);
    }

    [Fact]
    public void A_saved_loop_spans_its_ends_and_is_listed_before_the_cues_so_flags_draw_over_it()
    {
        var marks = _painter.Layout(Layer(points:
        [
            new MemoryPoint(1, 8.0, null, CueColour.Red, null, false),
            new MemoryPoint(2, 9.0, 11.0, CueColour.Aqua, null, true),
            new MemoryPoint(4, -10.0, 1.0, CueColour.Orange, null, false), // ends at x = -50: off screen
        ]), Width, Centre, PxPerSec);

        Assert.Equal(MemoryMarkKind.SavedLoop, marks[0].Kind);
        Assert.Equal(2, marks[0].Id);
        Assert.Equal(350f, marks[0].X, 3);
        Assert.Equal(450f, marks[0].EndX, 3);
        Assert.True(marks[0].IsActive);
        Assert.DoesNotContain(marks, m => m.Id == 4);
        Assert.Equal(MemoryMarkKind.MemoryCue, marks[^1].Kind);
    }

    [Fact]
    public void An_inactive_saved_loop_is_dimmed_the_active_and_the_running_one_are_not()
    {
        var marks = _painter.Layout(Layer(points:
        [
            new MemoryPoint(1, 9.0, 10.0, CueColour.Orange, null, false),
            new MemoryPoint(2, 11.0, 12.0, CueColour.Orange, null, true),
            new MemoryPoint(3, 13.0, 14.0, CueColour.Orange, null, false),
        ], running: 3), Width, Centre, PxPerSec);

        var orange = _cues[(int)CueColour.Orange];
        Assert.True(_painter.ColourOf(marks[0], _cues).Alpha < orange.Alpha);
        Assert.Equal(orange, _painter.ColourOf(marks[1], _cues));
        Assert.True(marks[2].IsRunning);
        Assert.Equal(orange, _painter.ColourOf(marks[2], _cues));
    }

    [Fact]
    public void Hot_cues_are_numbered_from_one_and_the_pending_loop_in_is_placed()
    {
        var marks = _painter.Layout(Layer(hotCues: [new HotCue(2, 9.0, CueColour.Green)], pendingIn: 10.5), Width, Centre, PxPerSec);

        Assert.Equal(MemoryMarkKind.HotCue, marks[0].Kind);
        Assert.Equal("3", marks[0].Label);
        Assert.Equal(350f, marks[0].X, 3);
        Assert.Equal(CueColour.Green, marks[0].Colour);
        Assert.Equal(MemoryMarkKind.PendingLoopIn, marks[1].Kind);
        Assert.Equal(425f, marks[1].X, 3);
    }

    [Fact]
    public void A_named_hot_cue_shows_its_number_then_its_name_and_an_unnamed_one_just_its_number()
    {
        var marks = _painter.Layout(Layer(hotCues: [new HotCue(0, 9.0, CueColour.Pink, "Drop"), new HotCue(1, 12.0, CueColour.Blue)]),
            Width, Centre, PxPerSec);

        Assert.Equal("1 Drop", marks[0].Label);
        Assert.Equal("2", marks[1].Label);
    }

    [Fact]
    public void A_long_hot_cue_name_is_ellipsised_to_the_tab_cap()
    {
        var marks = _painter.Layout(Layer(hotCues: [new HotCue(0, 9.0, CueColour.Pink, new string('W', 80))]), Width, Centre, PxPerSec);
        var label = marks[0].Label!;

        Assert.EndsWith("…", label);
        Assert.StartsWith("1 W", label);
        Assert.True(label.Length < 40);
    }

    [Fact]
    public void A_named_tab_that_would_run_into_the_next_hot_cue_falls_back_to_its_number()
    {
        // 0.2 s apart = 10 px: far less than a "1 Intro" tab.
        var marks = _painter.Layout(Layer(hotCues: [new HotCue(0, 9.0, CueColour.Pink, "Intro"), new HotCue(1, 9.2, CueColour.Blue, "Drop")]),
            Width, Centre, PxPerSec);

        Assert.Equal("1", marks[0].Label);
        Assert.Equal("2 Drop", marks[1].Label);
    }

    [Fact]
    public void A_named_hot_cue_left_of_the_screen_still_draws_when_its_tab_reaches_in()
    {
        // x = -40: a bare number tab (13 px) would be culled, a named tab is not.
        var named = _painter.Layout(Layer(hotCues: [new HotCue(0, Centre - 440 / PxPerSec, CueColour.Pink, "Intro")]), Width, Centre, PxPerSec).Count;
        var bare = _painter.Layout(Layer(hotCues: [new HotCue(0, Centre - 440 / PxPerSec, CueColour.Pink)]), Width, Centre, PxPerSec).Count;

        Assert.Equal(1, named);
        Assert.Equal(0, bare);
    }

    [Fact]
    public void Drawing_puts_the_flag_and_the_hot_cue_tab_in_their_colours()
    {
        using var bitmap = new SKBitmap(800, 200);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Black);
            _painter.Draw(canvas, Layer(points: [new MemoryPoint(1, 12.0, null, CueColour.Purple, null, false)],
                hotCues: [new HotCue(0, 8.0, CueColour.Pink)]), Width, 200, Centre, PxPerSec);
        }

        Assert.Equal(_cues[(int)CueColour.Purple], bitmap.GetPixel(500 + 4, 20));   // inside the flag
        Assert.Equal(_cues[(int)CueColour.Pink], bitmap.GetPixel(300 + 2, 200 - 2)); // the tab's corner, clear of the number
        Assert.Equal(SKColors.Black, bitmap.GetPixel(600, 100));                      // nothing drawn between
    }

    [Fact]
    public void The_running_loop_gets_a_handle_on_both_edges()
    {
        using var bitmap = new SKBitmap(800, 200);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.Black);
            _painter.Draw(canvas, Layer(loopStart: 9.0, loopEnd: 11.0), Width, 200, Centre, PxPerSec);
        }

        Assert.Equal(SKColors.Lime, bitmap.GetPixel(350, 100));
        Assert.Equal(SKColors.Lime, bitmap.GetPixel(450, 100));
        Assert.Equal(SKColors.Black, bitmap.GetPixel(400, 100));
    }

    [Fact]
    public void Named_hot_cues_allocate_nothing_on_a_steady_frame()
    {
        var layer = Layer(hotCues:
        [
            new HotCue(0, 6.0, CueColour.Pink, "Intro"),
            new HotCue(1, 9.0, CueColour.Blue, new string('W', 80)),
            new HotCue(2, 9.2, CueColour.Green, "Drop"),
            new HotCue(3, 14.0, CueColour.Red),
        ]);
        for (var i = 0; i < 5; i++) _painter.Layout(layer, Width, Centre + i, PxPerSec);

        var frame = 0;
        var result = new AllocationWindows(100).Measure(() => _painter.Layout(layer, Width, Centre + frame++ * 0.01, PxPerSec));

        Assert.Equal(0, result.AllocatingWindows);
    }

    [Fact]
    public void Renaming_a_hot_cue_changes_its_label_and_clearing_the_name_leaves_the_number()
    {
        string? Label(string? name) =>
            _painter.Layout(Layer(hotCues: [new HotCue(0, 9.0, CueColour.Pink, name)]), Width, Centre, PxPerSec)[0].Label;

        Assert.Equal("1 Intro", Label("Intro"));
        Assert.Equal("1 Drop", Label("Drop"));
        Assert.Equal("1", Label(null));
        Assert.Equal("1 Drop", Label(" Drop "));
    }

    [Fact]
    public void Two_hot_cues_in_the_wrong_order_still_shorten_only_the_earlier_one()
    {
        var marks = _painter.Layout(Layer(hotCues: [new HotCue(0, 9.2, CueColour.Pink, "Intro"), new HotCue(1, 9.0, CueColour.Blue, "Drop")]),
            Width, Centre, PxPerSec);

        Assert.Equal("1 Intro", marks[0].Label);
        Assert.Equal("2", marks[1].Label);
    }
}
