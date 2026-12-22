using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;
using Sholto.Interface.MainUI.ViewModels.MemoryPanel;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>The memory panel as XAML in a themed headless window: a row per point with its bar.beat, name and loop
/// length; the name box opens and takes focus for a rename; it is hidden and click-through while closed.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class MemoryPanelXamlTests
{
    public MemoryPanelXamlTests() => AvaloniaTestApp.EnsureStarted();

    private (MemoryPanelViewModel Vm, MemoryPanel View, TourTestWindow Window) Open()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var vm = new MemoryPanelViewModel(new MemoryCommands(0, bus));
        vm.SetGrid(0, 2.0);
        vm.SetPoints(
        [
            new MemoryPoint(1, 8.0, null, CueColour.Pink, "Drop", false),
            new MemoryPoint(2, 16.0, 32.0, CueColour.Orange, null, true),
            new MemoryPoint(3, 64.0, null, CueColour.Aqua, "Hook", false),
            new MemoryPoint(4, 96.0, 98.0, CueColour.Purple, null, false),
        ]);
        vm.SetRunning(2);
        var view = new MemoryPanel { DataContext = vm };
        var window = new TourTestWindow(460, 230, view);
        vm.Open();
        window.Settle();
        return (vm, view, window);
    }

    [Fact]
    public void Each_point_has_a_row_with_its_position_name_and_length()
    {
        var (_, view, window) = Open();
        try
        {
            var texts = view.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.Contains("5.1", texts);
            Assert.Contains("Drop", texts);
            Assert.Contains("9.1", texts);
            Assert.Contains("32", texts);   // the saved loop's 16 s at 120 BPM
            Assert.Contains("Hook", texts);
            Assert.Equal(4, view.GetVisualDescendants().OfType<CueColourDot>().Count(d => d.IsEffectivelyVisible));
        }
        finally { window.Close(); }
    }

    [Fact]
    public void Rename_opens_a_focused_name_box_on_that_row()
    {
        var (vm, view, window) = Open();
        try
        {
            vm.BeginRename(3);
            window.Settle();

            var box = view.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible);
            Assert.Equal("Hook", box.Text);
            Assert.True(box.IsFocused);
        }
        finally { window.Close(); }
    }

    [Fact]
    public void Closed_it_is_click_through()
    {
        var (vm, view, window) = Open();
        try
        {
            vm.Close();
            window.Settle();

            Assert.False(view.FindControl<Border>("Card")!.IsHitTestVisible);
        }
        finally { window.Close(); }
    }
}
