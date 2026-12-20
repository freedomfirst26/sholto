using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>A rounded rectangle filled with one of the theme's eight cue colours (from the bound waveform palette) at a
/// given <see cref="FillOpacity"/>: the face of a filled hot-cue pad. <see cref="OnBrush"/> is the theme's dark or light
/// brush, whichever reads on that colour, for the pad's text. Draws nothing until its palette arrives.</summary>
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

    public static readonly StyledProperty<IBrush?> DarkBrushProperty =
        AvaloniaProperty.Register<CueColourFill, IBrush?>(nameof(DarkBrush));

    public static readonly StyledProperty<IBrush?> LightBrushProperty =
        AvaloniaProperty.Register<CueColourFill, IBrush?>(nameof(LightBrush));

    public static readonly DirectProperty<CueColourFill, IBrush?> OnBrushProperty =
        AvaloniaProperty.RegisterDirect<CueColourFill, IBrush?>(nameof(OnBrush), o => o.OnBrush);

    private IBrush? _onBrush;
    private readonly SolidColorBrush _fill = new();

    static CueColourFill()
    {
        AffectsRender<CueColourFill>(ColourProperty, PaletteProperty, FillOpacityProperty, CornerRadiusValueProperty);
        ColourProperty.Changed.AddClassHandler<CueColourFill>((c, _) => c.UpdateOn());
        PaletteProperty.Changed.AddClassHandler<CueColourFill>((c, _) => c.UpdateOn());
        DarkBrushProperty.Changed.AddClassHandler<CueColourFill>((c, _) => c.UpdateOn());
        LightBrushProperty.Changed.AddClassHandler<CueColourFill>((c, _) => c.UpdateOn());
    }

    public CueColour Colour { get => GetValue(ColourProperty); set => SetValue(ColourProperty, value); }
    public WaveformPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public double FillOpacity { get => GetValue(FillOpacityProperty); set => SetValue(FillOpacityProperty, value); }
    public double CornerRadiusValue { get => GetValue(CornerRadiusValueProperty); set => SetValue(CornerRadiusValueProperty, value); }

    /// <summary>Brush for text on a dark colour (the theme's bright text).</summary>
    public IBrush? LightBrush { get => GetValue(LightBrushProperty); set => SetValue(LightBrushProperty, value); }

    /// <summary>Brush for text on a light colour (the theme's deep background).</summary>
    public IBrush? DarkBrush { get => GetValue(DarkBrushProperty); set => SetValue(DarkBrushProperty, value); }

    /// <summary>The text brush that reads on the current colour.</summary>
    public IBrush? OnBrush => _onBrush;

    private void UpdateOn()
    {
        IBrush? next = LightBrush;
        if (Palette is { Cues.Count: > 0 } palette)
        {
            var c = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
            next = Luminance(c) > LuminanceCutoff ? DarkBrush : LightBrush;
        }
        RaisePropertyChanged(OnBrushProperty, _onBrush, _onBrush = next);
    }

    /// <summary>WCAG relative luminance above which the colour takes dark text (about the point where dark and light text
    /// contrast equally).</summary>
    private const double LuminanceCutoff = 0.18;

    private double Luminance(Color c)
    {
        double Lin(byte v) { var s = v / 255.0; return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    public override void Render(DrawingContext context)
    {
        if (Palette is not { Cues.Count: > 0 } palette) return;
        _fill.Color = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
        _fill.Opacity = FillOpacity;
        context.DrawRectangle(_fill, null, new Rect(Bounds.Size), CornerRadiusValue, CornerRadiusValue);
    }
}
