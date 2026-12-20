using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>A rounded rectangle filled with one of the theme's eight cue colours (from the bound waveform palette) at a
/// given <see cref="FillOpacity"/>: the tint of a filled hot-cue pad. Draws nothing until its palette arrives.</summary>
public sealed class CueColourFill : Control
{
    public static readonly StyledProperty<CueColour> ColourProperty =
        AvaloniaProperty.Register<CueColourFill, CueColour>(nameof(Colour));

    public static readonly StyledProperty<WaveformPalette?> PaletteProperty =
        AvaloniaProperty.Register<CueColourFill, WaveformPalette?>(nameof(Palette));

    public static readonly StyledProperty<double> FillOpacityProperty =
        AvaloniaProperty.Register<CueColourFill, double>(nameof(FillOpacity), 0.3);

    public static readonly StyledProperty<double> CornerRadiusValueProperty =
        AvaloniaProperty.Register<CueColourFill, double>(nameof(CornerRadiusValue), 8);

    private readonly SolidColorBrush _fill = new();

    static CueColourFill()
    {
        AffectsRender<CueColourFill>(ColourProperty, PaletteProperty, FillOpacityProperty, CornerRadiusValueProperty);
    }

    public CueColour Colour { get => GetValue(ColourProperty); set => SetValue(ColourProperty, value); }
    public WaveformPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public double FillOpacity { get => GetValue(FillOpacityProperty); set => SetValue(FillOpacityProperty, value); }
    public double CornerRadiusValue { get => GetValue(CornerRadiusValueProperty); set => SetValue(CornerRadiusValueProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Palette is not { Cues.Count: > 0 } palette) return;
        _fill.Color = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
        _fill.Opacity = FillOpacity;
        context.DrawRectangle(_fill, null, new Rect(Bounds.Size), CornerRadiusValue, CornerRadiusValue);
    }
}
