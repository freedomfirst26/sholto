using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tests.Theming;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The phrase-transition colour is the theme's optional "transition" key; a theme without it uses its
/// <c>primary</c>. The waveform and minimap palettes and the <c>SholtoTransition</c> brush all carry it.</summary>
public sealed class TransitionColourTests
{
    public TransitionColourTests() => AvaloniaTestApp.EnsureStarted();

    [Fact]
    public void Missing_key_follows_primary()
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var classic = stack.Catalog.All.Single(t => t.Name == "Classic");

        Assert.Equal(Color.Parse("#00FFCC"), classic.Transition);
        Assert.Equal(((ISolidColorBrush)classic.Primary).Color, classic.Transition);
        Assert.Equal(classic.Transition, classic.Waveform.Transition);
        Assert.Equal(classic.Transition, classic.Minimap.Transition);
    }

    [Fact]
    public void Key_overrides_primary()
    {
        var theme = new TestThemes().Create("""
            "transition": "#112233"
            """);
        var expected = Color.Parse("#112233");

        Assert.Equal(expected, theme.Transition);
        Assert.Equal(expected, theme.Waveform.Transition);
        Assert.Equal(expected, theme.Minimap.Transition);
        var resources = new ThemeBrushesFactory().Create(theme);
        Assert.Equal(expected, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoTransition"]).Color);
    }
}
