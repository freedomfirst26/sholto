using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The top bar's "?" in the real main window: it sits at the window's top-right, names itself for tooltips and
/// screen readers, draws the theme's help glyph, and a mouse click on it opens the tour's menu, as F1 does.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TourHelpButtonTests
{
    [Fact]
    public void Clicking_the_question_mark_opens_the_tour_menu()
    {
        var rig = new TourWindowRig();
        Assert.False(rig.Tour.Menu.IsOpen);
        var centre = Button(rig).TranslatePoint(new Point(Button(rig).Bounds.Width / 2, Button(rig).Bounds.Height / 2), rig.Window)!.Value;

        rig.Window.MouseDown(centre, MouseButton.Left);
        rig.Window.MouseUp(centre, MouseButton.Left);
        rig.Settle();

        Assert.True(rig.Tour.Menu.IsOpen);
        rig.Close();
    }

    [Fact]
    public void The_question_mark_sits_at_the_top_right()
    {
        var rig = new TourWindowRig();
        var button = Button(rig);
        var topLeft = button.TranslatePoint(new Point(0, 0), rig.Window)!.Value;

        Assert.True(button.IsEffectivelyVisible);
        Assert.True(topLeft.Y < 40, $"not in the top bar: {topLeft}");
        Assert.True(rig.Window.Bounds.Width - (topLeft.X + button.Bounds.Width) < 24, $"not at the right edge: {topLeft}");
        rig.Close();
    }

    [Fact]
    public void The_question_mark_is_named_and_draws_the_theme_help_glyph()
    {
        var rig = new TourWindowRig();
        var button = Button(rig);

        Assert.Equal("Tour (F1)", ToolTip.GetTip(button));
        Assert.Equal("Tour (F1)", AutomationProperties.GetName(button));
        Assert.True(Application.Current!.TryFindResource("TourHelpGlyph", out var glyph));
        var path = button.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single();
        Assert.Same(glyph, path.Data);
        Assert.IsAssignableFrom<Geometry>(path.Data);
        rig.Close();
    }

    private Button Button(TourWindowRig rig) => rig.Window.FindControl<Button>("TourHelpButton")!;
}
