using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>The guide's pointer and spotlight colours come from the theme's optional "guide" group, else from
/// <c>Themes/defaults.json</c>; the brushes factory publishes both as <c>SholtoGuide…</c> resources.</summary>
public sealed class GuidePaletteTests
{
    public GuidePaletteTests() => AvaloniaTestApp.EnsureStarted();

    [Fact]
    public void A_theme_without_a_guide_group_takes_the_defaults()
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        Assert.True(stack.Defaults.TryGetColor("guide.pointer", out var pointer));
        Assert.True(stack.Defaults.TryGetColor("guide.spotlight", out var spotlight));
        foreach (var theme in stack.Catalog.All.Where(t => !t.IsUser))
        {
            Assert.Equal(pointer, theme.Guide.Pointer);
            Assert.Equal(spotlight, theme.Guide.Spotlight);
        }
    }

    [Fact]
    public void A_theme_guide_group_overrides_the_default()
    {
        var themes = new TestThemes();
        var theme = themes.Create("""
            "guide": { "pointer": "#112233" }
            """);
        Assert.Equal(Color.Parse("#112233"), theme.Guide.Pointer);
        Assert.True(themes.Defaults.TryGetColor("guide.spotlight", out var spotlight));
        Assert.Equal(spotlight, theme.Guide.Spotlight);
    }

    [Fact]
    public void The_brushes_factory_publishes_both_guide_brushes()
    {
        var theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Catalog.All[0];
        var resources = new ThemeBrushesFactory().Create(theme);
        Assert.Equal(theme.Guide.Pointer, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoGuidePointer"]).Color);
        Assert.Equal(theme.Guide.Spotlight, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoGuideSpotlight"]).Color);
    }
}
