using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>The genre chip follows the theme's accent pair unless the theme sets "tags.genreChipBg/Fg".</summary>
public sealed class GenreChipThemeTests
{
    public GenreChipThemeTests() => AvaloniaTestApp.EnsureStarted();

    private static SholtoTheme Build(string tags)
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var factory = new SholtoThemeFactory(
            new WaveformPaletteFactory(new TestWaveformPresets().Create(), stack.Defaults), new MinimapPaletteFactory(),
            stack.Defaults);
        return factory.Create($$"""
            {
              "name": "Genre Test", "bgDeep": "#111111", "surface": "#1A1A1A", "surfaceRaised": "#222222",
              "border": "#333333", "primary": "#00FFCC", "accent": "#F0408A", "accentBg": "#33F0408A",
              "mint": "#FFFFFF", "textBright": "#EEEEEE", "textMuted": "#888888", "playedFadeColor": "#111111",
              "waveformPalette": "Bands",
              "camelotPalette": { "hueOffset": 0, "saturation": 0.78, "majorLightness": 0.55, "minorLightness": 0.42,
                                  "onChipForeground": "#101820" }{{tags}}
            }
            """);
    }

    [Fact]
    public void Without_genre_keys_the_chip_uses_the_accent_pair()
    {
        var theme = Build("");
        Assert.Equal(Color.Parse("#33F0408A"), theme.Tags.GenreChipBg);
        Assert.Equal(Color.Parse("#F0408A"), theme.Tags.GenreChipFg);
        Assert.Equal(Color.Parse("#FFFFFF"), theme.Tags.GenreChipText);
    }

    [Fact]
    public void Theme_genre_keys_win()
    {
        var theme = Build(", \"tags\": { \"genreChipBg\": \"#102030\", \"genreChipFg\": \"#405060\", \"genreChipText\": \"#708090\" }");
        Assert.Equal(Color.Parse("#102030"), theme.Tags.GenreChipBg);
        Assert.Equal(Color.Parse("#405060"), theme.Tags.GenreChipFg);
        Assert.Equal(Color.Parse("#708090"), theme.Tags.GenreChipText);
    }
}
