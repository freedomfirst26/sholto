using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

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
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var factory = new SholtoThemeFactory(
            new WaveformPaletteFactory(new TestWaveformPresets().Create(), stack.Defaults), new MinimapPaletteFactory(),
            stack.Defaults);
        var theme = factory.Create("""
            {
              "name": "Transition Test", "bgDeep": "#111111", "surface": "#1A1A1A", "surfaceRaised": "#222222",
              "border": "#333333", "primary": "#00FFCC", "accent": "#FFC700", "accentBg": "#33FFC700",
              "mint": "#FFFFFF", "textBright": "#EEEEEE", "textMuted": "#888888", "playedFadeColor": "#111111",
              "waveformPalette": "Bands",
              "camelotPalette": { "hueOffset": 0, "saturation": 0.78, "majorLightness": 0.55, "minorLightness": 0.42,
                                  "onChipForeground": "#101820" },
              "transition": "#112233"
            }
            """);
        var expected = Color.Parse("#112233");

        Assert.Equal(expected, theme.Transition);
        Assert.Equal(expected, theme.Waveform.Transition);
        Assert.Equal(expected, theme.Minimap.Transition);
        var resources = new ThemeBrushesFactory().Create(theme);
        Assert.Equal(expected, Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoTransition"]).Color);
    }
}
