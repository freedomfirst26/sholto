using Avalonia.Media;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests;

public class CueLabelContrastTests
{
    private static readonly CueLabelPicker Picker = new();

    private static IReadOnlyList<SholtoTheme> Themes()
    {
        AvaloniaTestApp.EnsureStarted();
        return new ThemeStackFactory(new RecordingLogFactory()).Build().Catalog.All;
    }

    [Fact]
    public void Every_pad_label_reads_at_4_5_to_1_on_every_cue_colour_of_every_bundled_theme()
    {
        foreach (var theme in Themes())
        {
            var dark = ((ISolidColorBrush)theme.BgDeep).Color;
            var light = ((ISolidColorBrush)theme.TextBright).Color;
            for (var i = 0; i < theme.Waveform.Cues.Count; i++)
            {
                var pad = theme.Waveform.Cues[i];
                var (text, chip) = Picker.Pick(pad, dark, light);
                var effective = chip ? Picker.Contrast(text, dark) : Picker.Contrast(text, pad);
                Assert.True(effective >= CueLabelPicker.MinContrast, $"{theme.Name} cue {i}: {effective:0.00}:1");
            }
        }
    }

    [Fact]
    public void The_higher_contrast_of_dark_and_light_is_picked()
    {
        var black = Color.FromRgb(0, 0, 0);
        var white = Color.FromRgb(255, 255, 255);
        Assert.Equal(black, Picker.Pick(Color.FromRgb(255, 255, 0), black, white).Text);
        Assert.Equal(white, Picker.Pick(Color.FromRgb(0, 0, 160), black, white).Text);
    }

    [Fact]
    public void A_pad_that_neither_theme_colour_reaches_4_5_on_gets_a_dark_chip()
    {
        var dark = Color.FromRgb(70, 70, 70);
        var light = Color.FromRgb(190, 190, 190);
        var (text, chip) = Picker.Pick(Color.FromRgb(128, 128, 128), dark, light);
        Assert.True(chip);
        Assert.Equal(light, text);
    }
}
