using Avalonia.Media;
using Sholto.Data;
using Sholto.Interface.MainUI.Tests.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>The eight cue colours (memory cues, saved loops, hot cues) come from the theme's optional "cues" group,
/// else from <c>Themes/defaults.json</c>; <see cref="WaveformPalette.Cues"/> is indexed by <see cref="CueColour"/>
/// and the brushes factory publishes each as a <c>SholtoCue…</c> resource.</summary>
public sealed class CueColoursTests
{
    private const string ThemeWithoutCues = """
        {
          "name": "Cue Test", "bgDeep": "#111111", "surface": "#1A1A1A", "surfaceRaised": "#222222",
          "border": "#333333", "primary": "#00FFCC", "accent": "#FFC700", "accentBg": "#33FFC700",
          "mint": "#FFFFFF", "textBright": "#EEEEEE", "textMuted": "#888888", "playedFadeColor": "#111111",
          "waveformPalette": "Bands",
          "camelotPalette": { "hueOffset": 0, "saturation": 0.78, "majorLightness": 0.55, "minorLightness": 0.42,
                              "onChipForeground": "#101820" }
        }
        """;

    private readonly string[] _defaults =
        ["#FF4FA3", "#E62828", "#FF8C2A", "#FFD63D", "#34F06F", "#2BD9C9", "#3D8BFF", "#9A6BFF"];

    public CueColoursTests() => AvaloniaTestApp.EnsureStarted();

    private SholtoThemeFactory Factory()
    {
        var stack = new ThemeStackFactory(new RecordingLogFactory()).Build();
        return new SholtoThemeFactory(
            new WaveformPaletteFactory(new TestWaveformPresets().Create(), stack.Defaults), new MinimapPaletteFactory(),
            stack.Defaults);
    }

    [Fact]
    public void DefaultsGiveEightCueColours()
    {
        var theme = Factory().Create(ThemeWithoutCues);

        Assert.Equal(Enum.GetValues<CueColour>().Length, theme.Waveform.Cues.Count);
        Assert.Equal(_defaults.Select(Color.Parse), theme.Waveform.Cues);
    }

    [Fact]
    public void ThemeOverridesOneCueColour()
    {
        var json = ThemeWithoutCues.TrimEnd().TrimEnd('}') + """, "cues": { "red": "#112233" } }""";
        var theme = Factory().Create(json);

        for (var i = 0; i < _defaults.Length; i++)
        {
            var expected = (CueColour)i == CueColour.Red ? Color.Parse("#112233") : Color.Parse(_defaults[i]);
            Assert.Equal(expected, theme.Waveform.Cues[i]);
        }
    }

    [Fact]
    public void The_palette_factory_alone_gives_the_default_cue_colours()
    {
        var palette = new TestWaveformPalette().Create();

        Assert.Equal(_defaults.Select(Color.Parse), palette.Cues);
    }

    [Fact]
    public void The_brushes_factory_publishes_one_brush_per_cue_colour()
    {
        var theme = Factory().Create(ThemeWithoutCues);
        var resources = new ThemeBrushesFactory().Create(theme);

        foreach (var colour in Enum.GetValues<CueColour>())
        {
            var brush = Assert.IsAssignableFrom<ISolidColorBrush>(resources["SholtoCue" + colour]);
            Assert.Equal(theme.Waveform.Cues[(int)colour], brush.Color);
        }
    }
}
