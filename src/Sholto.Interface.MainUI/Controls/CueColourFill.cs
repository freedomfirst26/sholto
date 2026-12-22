using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data.Mixer;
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

    public static readonly DirectProperty<CueColourFill, IBrush?> ChipBrushProperty =
        AvaloniaProperty.RegisterDirect<CueColourFill, IBrush?>(nameof(ChipBrush), o => o.ChipBrush);

    private const double ChipAlpha = 0.85;

    private readonly CueLabelPicker _picker = new();
    private IBrush? _chipBrush;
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

    /// <summary>The text brush that reads on the current colour: the dark or light brush with the higher WCAG contrast
    /// (the light one, on a chip, when neither reaches 4.5:1).</summary>
    public IBrush? OnBrush => _onBrush;

    /// <summary>A dark chip to put behind the label when neither brush reads on the colour; null when none is needed.</summary>
    public IBrush? ChipBrush => _chipBrush;

    private void UpdateOn()
    {
        IBrush? next = LightBrush, chip = null;
        if (Palette is { Cues.Count: > 0 } palette && DarkBrush is ISolidColorBrush dark && LightBrush is ISolidColorBrush light)
        {
            var c = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
            var (text, needsChip) = _picker.Pick(c, dark.Color, light.Color);
            next = text == dark.Color ? DarkBrush : LightBrush;
            if (needsChip) chip = new SolidColorBrush(dark.Color, ChipAlpha);
        }
        RaisePropertyChanged(OnBrushProperty, _onBrush, _onBrush = next);
        RaisePropertyChanged(ChipBrushProperty, _chipBrush, _chipBrush = chip);
    }

    public override void Render(DrawingContext context)
    {
        if (Palette is not { Cues.Count: > 0 } palette) return;
        _fill.Color = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
        _fill.Opacity = FillOpacity;
        context.DrawRectangle(_fill, null, new Rect(Bounds.Size), CornerRadiusValue, CornerRadiusValue);
    }
}
