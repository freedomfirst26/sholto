using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>Every phrase-transition picture is a geometry in <c>Themes/TransitionIcons.axaml</c>, merged into the
/// app's resources, drawn on the 24×24 grid, and each has its own shape.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TransitionIconsTests
{
    private readonly Rect _grid = new(0, 0, 24, 24);

    public TransitionIconsTests() => AvaloniaTestApp.EnsureStarted();

    [Theory]
    [InlineData("TransitionClockIcon")]
    [InlineData("TransitionMixIcon")]
    [InlineData("TransitionPencilIcon")]
    [InlineData("TransitionBlendIcon")]
    [InlineData("TransitionCutIcon")]
    [InlineData("TransitionRefusedIcon")]
    public void Every_icon_resolves(string key)
    {
        var glyph = Glyph(key);
        Assert.True(_grid.Contains(glyph.Bounds), $"{key} leaves the 24×24 grid: {glyph.Bounds}");
        Assert.True(glyph.Bounds.Width > 4 && glyph.Bounds.Height > 4, $"{key} is too small: {glyph.Bounds}");
    }

    [Fact]
    public void The_clock_and_refused_icons_differ_in_shape()
    {
        // The clock's hands meet at its centre; the refused circle's slash crosses its centre too, but only the
        // slash reaches the inside near the upper-left rim, along the diagonal.
        var clock = Glyph("TransitionClockIcon");
        var refused = Glyph("TransitionRefusedIcon");

        Assert.True(clock.FillContains(new Point(12, 12)));
        Assert.True(refused.FillContains(new Point(12, 12)));
        Assert.False(clock.FillContains(new Point(7.5, 7.5)));
        Assert.True(refused.FillContains(new Point(7.5, 7.5)));
    }

    private Geometry Glyph(string key)
    {
        Assert.True(Application.Current!.TryFindResource(key, out var value), $"{key} is not a resource");
        return Assert.IsAssignableFrom<Geometry>(value);
    }
}
