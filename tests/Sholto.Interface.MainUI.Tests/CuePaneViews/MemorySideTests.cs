using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.Tests.CuePaneViews;

/// <summary>The slide-out's other side as the DJ meets it, driven by real pointer input: the switch, the rows of memory
/// cues and saved loops, going there against editing, and Rename from the waveform.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class MemorySideTests
{
    private readonly MemoryPoint[] _points =
    [
        new(1, 4, null, CueColour.Red, "Vocals in", false),
        new(2, 8, 12, CueColour.Aqua, "A very long name for the breakdown loop", true),
        new(3, 32, null, CueColour.Yellow, null, false),
    ];

    private MemoryPoint[] Many(int count) => [.. Enumerable.Range(1, count).Select(i => new MemoryPoint(i, 4 * i, null, (CueColour)(i % 8), $"Cue {i}", false))];

    private T Named<T>(CuePaneRig rig, string name) where T : Control => rig.View.FindControl<T>(name)!;

    private Button Row(CuePaneRig rig, int id) => Named<ItemsControl>(rig, "MemoryList").GetVisualDescendants().OfType<Button>()
        .First(b => b.Classes.Contains("row") && b.DataContext is MemoryRowViewModel row && row.Id == id);

    private Button Part(CuePaneRig rig, int id, string part) => Row(rig, id).GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains(part));

    private CuePaneRig Open(MemoryPoint[] points, int cues = 2)
    {
        var rig = new CuePaneRig(cues, memory: points);
        rig.Vm.Toggle();
        rig.Settle();
        return rig;
    }

    private CuePaneRig OpenOnMemory(MemoryPoint[] points)
    {
        var rig = Open(points);
        rig.Click(Named<Button>(rig, "MemorySide"));
        return rig;
    }

    [Theory]
    [InlineData(2, 3, true, false)]
    [InlineData(0, 3, true, true)]
    [InlineData(0, 0, false, false)]
    public void On_load_it_opens_on_the_side_that_has_something(int cues, int points, bool opens, bool onMemory)
    {
        var rig = new CuePaneRig(cues, memory: Many(points));
        try
        {
            Assert.Equal((opens, onMemory), (rig.OpenedOnLoad, rig.OpenedOnMemory));
            Assert.True(rig.Vm.IsHotSide);   // closed again, it is back on its hot cues
            Assert.Equal(cues.ToString(), rig.Count);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_switch_shows_both_counts_and_changes_the_list()
    {
        var rig = Open(_points);
        try
        {
            Assert.Equal("2", Named<TextBlock>(rig, "HotCount").Text);
            Assert.Equal("3", Named<TextBlock>(rig, "MemoryCount").Text);
            Assert.True(Named<ItemsControl>(rig, "HotRows").IsVisible);
            Assert.False(Named<Panel>(rig, "MemoryRows").IsVisible);

            rig.Click(Named<Button>(rig, "MemorySide"));
            Assert.False(Named<ItemsControl>(rig, "HotRows").IsVisible);
            Assert.Equal([1, 2, 3], rig.Vm.Memory.Rows.Select(r => r.Id));
            Assert.All(rig.Vm.Memory.Rows, row => Assert.Equal(24, Row(rig, row.Id).Bounds.Height));
            Assert.Equal(248, rig.CardShown);

            rig.Click(Named<Button>(rig, "HotSide"));
            Assert.True(Named<ItemsControl>(rig, "HotRows").IsVisible);
            Assert.True(rig.Vm.IsOpen);
            Assert.Equal(0, rig.WaveformPresses);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_click_on_the_bar_number_goes_there_and_stays_open_and_one_on_the_row_edits()
    {
        var rig = OpenOnMemory(_points);
        var called = new F9RecordingCommandHandler<CallMemoryPoint>();
        rig.Bus.Register(called);
        try
        {
            var plate = Part(rig, 3, "goto");
            var corner = plate.TranslatePoint(new Point(2, 1), rig.Window)!.Value;
            rig.Click(corner.X, corner.Y);   // its whole height is the target
            Assert.Equal(3, Assert.Single(called.Received).Id);
            Assert.True(rig.Vm.IsOpen);
            Assert.All(rig.Vm.Memory.Rows, row => Assert.False(row.IsEditing));

            rig.Click(Row(rig, 1));
            Assert.Single(called.Received);
            var edited = rig.Vm.Memory.RowFor(1)!;
            Assert.True(edited.IsEditing);
            Assert.Equal("Vocals in", edited.EditName);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void The_star_and_the_x_work_from_the_row_without_editing_it()
    {
        var rig = OpenOnMemory(_points);
        var updated = new F9RecordingCommandHandler<UpdateMemoryPoint>();
        var deleted = new F9RecordingCommandHandler<DeleteMemoryPoint>();
        rig.Bus.Register(updated);
        rig.Bus.Register(deleted);
        try
        {
            rig.Click(Part(rig, 2, "star"));
            Assert.False(Assert.Single(updated.Received).Point.IsActiveLoop);

            Assert.False(Part(rig, 1, "padx").IsVisible);
            var name = Row(rig, 1).TranslatePoint(new Point(100, 12), rig.Window)!.Value;
            rig.Move(name.X, name.Y);
            Assert.True(Part(rig, 1, "padx").IsVisible);
            rig.Click(Part(rig, 1, "padx"));
            Assert.Equal(1, Assert.Single(deleted.Received).Id);
            Assert.All(rig.Vm.Memory.Rows, row => Assert.False(row.IsEditing));
            Assert.False(Part(rig, 3, "star").IsVisible);   // only a loop has one
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_long_list_scrolls_with_a_thumb_and_scrolling_ends_the_edit()
    {
        var rig = OpenOnMemory(Many(20));
        try
        {
            var thumb = Named<Border>(rig, "ScrollThumb");
            Assert.True(thumb.IsVisible);
            Assert.InRange(thumb.TranslatePoint(new Point(thumb.Bounds.Width, 0), rig.Window)!.Value.X, CuePaneRig.Width - 6, CuePaneRig.Width);
            var top = thumb.Bounds.Y;

            rig.Click(Row(rig, 2));
            Assert.True(rig.Vm.Memory.RowFor(2)!.IsEditing);
            Named<ScrollViewer>(rig, "MemoryScroll").Offset = new Vector(0, 120);
            rig.Settle();
            Assert.False(rig.Vm.Memory.RowFor(2)!.IsEditing);
            Assert.True(thumb.Bounds.Y > top);

            rig.Vm.Close();
            rig.Settle();
            Assert.True(rig.Vm.IsHotSide);
            Assert.Equal(0, Named<ScrollViewer>(rig, "MemoryScroll").Offset.Y);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_short_list_has_no_thumb_and_an_empty_one_says_how_to_fill_it()
    {
        var rig = OpenOnMemory(_points);
        try
        {
            Assert.False(Named<Border>(rig, "ScrollThumb").IsVisible);
            Assert.False(Named<TextBlock>(rig, "MemoryHint").IsVisible);
            rig.Vm.Memory.SetPoints([]);
            rig.Settle();
            Assert.True(Named<TextBlock>(rig, "MemoryHint").IsVisible);
        }
        finally { rig.Close(); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Rename_on_the_waveform_slides_out_to_that_row_ready_to_type(bool reducedMotion)
    {
        var rig = new CuePaneRig(2, reducedMotion, memory: Many(20));
        try
        {
            rig.Vm.EditMemory(18);
            var row = rig.Vm.Memory.RowFor(18)!;
            var watch = Stopwatch.StartNew();
            while (!row.IsEditing)
            {
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), "the row never opened");
                Thread.Sleep(5);
                rig.Settle();
            }
            rig.Settle();
            Assert.True(rig.Vm.IsMemorySide);
            Assert.Equal(248, rig.CardShown);
            Assert.True(row.IsEditing);   // the scroll that brought it into sight did not close it
            var y = Row(rig, 18).TranslatePoint(new Point(0, 0), rig.Window)!.Value.Y;
            Assert.InRange(y, 20, CuePaneRig.Height - 24);
            rig.Save($"memory-side-rename-{reducedMotion}.png");
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Changing_side_ends_the_edit()
    {
        var rig = OpenOnMemory(_points);
        try
        {
            rig.Click(Row(rig, 1));
            rig.Vm.ShowHotCues();
            rig.Settle();
            Assert.False(rig.Vm.Memory.RowFor(1)!.IsEditing);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Opening_a_second_row_moves_the_popover_there()
    {
        var rig = OpenOnMemory(Many(8));
        try
        {
            rig.Click(Row(rig, 8));   // its popover opens above it, clear of row 1
            Assert.True(rig.Vm.Memory.RowFor(8)!.IsEditing);
            rig.Click(Row(rig, 1));
            if (!rig.Vm.Memory.RowFor(1)!.IsEditing) rig.Click(Row(rig, 1));   // the first click may only dismiss
            Assert.False(rig.Vm.Memory.RowFor(8)!.IsEditing);
            Assert.True(rig.Vm.Memory.RowFor(1)!.IsEditing);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void A_hot_cues_own_buttons_do_not_also_click_its_row()
    {
        var rig = Open([]);
        var modes = new F9RecordingCommandHandler<SetHotCueMode>();
        var deleted = new F9RecordingCommandHandler<DeleteHotCue>();
        rig.Bus.Register(modes);
        rig.Bus.Register(deleted);
        try
        {
            var row = rig.View.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("row"));
            var buttons = row.GetVisualDescendants().OfType<Button>().ToList();
            rig.Click(buttons.First(b => b.Classes.Contains("plate")));
            Assert.Single(modes.Received);
            Assert.False(rig.Vm.Card.Pads[0].IsEditing);
            rig.Click(buttons.First(b => b.Classes.Contains("padx")));
            Assert.Single(deleted.Received);
            Assert.False(rig.Vm.Card.Pads[0].IsEditing);

            rig.Click(row);
            Assert.True(rig.Vm.Card.Pads[0].IsEditing);
        }
        finally { rig.Close(); }
    }

    [Fact]
    public void Closed_the_switch_is_put_away()
    {
        var rig = new CuePaneRig(2, memory: _points);
        try
        {
            Assert.False(Named<Grid>(rig, "Switch").IsVisible);
            rig.Move(CuePaneRig.Width - 20, CuePaneRig.Height / 2);
            Assert.False(Named<Grid>(rig, "Switch").IsVisible);
            Assert.False(rig.Vm.IsOpen);
        }
        finally { rig.Close(); }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(20)]
    public void Each_state_is_saved_as_a_picture(int points)
    {
        var rig = OpenOnMemory(points == 3 ? _points : Many(points));
        try
        {
            rig.Vm.Memory.SetRunning(2);
            rig.Settle();
            rig.Save($"memory-side-{points}.png");
            if (points == 0) return;
            var name = Row(rig, 1).TranslatePoint(new Point(110, 12), rig.Window)!.Value;
            rig.Move(name.X, name.Y);
            rig.Save($"memory-side-{points}-hover.png");
            rig.Click(Row(rig, 2));
            rig.Save($"memory-side-{points}-edit.png");
        }
        finally { rig.Close(); }
    }
}
