using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.Theming;

/// <summary>Builds themes from the smallest valid theme JSON plus the keys under test, over the real bundled
/// defaults and waveform presets.</summary>
internal sealed class TestThemes
{
    public TestThemes()
    {
        AvaloniaTestApp.EnsureStarted();
        Defaults = new ThemeStackFactory(new RecordingLogFactory()).Build().Defaults;
    }

    public IThemeDefaults Defaults { get; }

    /// <param name="extraKeys">More top-level JSON members, comma separated, for example <c>"knob": { "arc": "#FF00AA" }</c>.</param>
    public SholtoTheme Create(string extraKeys = "")
    {
        var factory = new SholtoThemeFactory(
            new WaveformPaletteFactory(new TestWaveformPresets().Create(), Defaults), new MinimapPaletteFactory(), Defaults);
        return factory.Create($$"""
            {
              "name": "Test", "bgDeep": "#111111", "surface": "#1A1A1A", "surfaceRaised": "#222222",
              "border": "#333333", "primary": "#00FFCC", "accent": "#FFC700", "accentBg": "#33FFC700",
              "mint": "#FFFFFF", "textBright": "#EEEEEE", "textMuted": "#888888", "playedFadeColor": "#111111",
              "waveformPalette": "Bands",
              "camelotPalette": { "hueOffset": 0, "saturation": 0.78, "majorLightness": 0.55, "minorLightness": 0.42,
                                  "onChipForeground": "#101820" }{{(extraKeys == "" ? "" : ", " + extraKeys)}}
            }
            """);
    }
}
