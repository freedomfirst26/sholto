using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>A round dot in one of the eight cue colours, from the bound waveform palette (the theme's cue colours),
/// with an optional ring when <see cref="IsSelected"/>. Draws nothing until its palette arrives.</summary>
public sealed class CueColourDot : Control
{
    private const double RingThickness = 2;

    public static readonly StyledProperty<CueColour> ColourProperty =
        AvaloniaProperty.Register<CueColourDot, CueColour>(nameof(Colour));

    /// <summary>The theme's waveform palette (bound via DynamicResource SholtoWaveformPalette); its <c>Cues</c> are the colours.</summary>
    public static readonly StyledProperty<WaveformPalette?> PaletteProperty =
        AvaloniaProperty.Register<CueColourDot, WaveformPalette?>(nameof(Palette));

    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<CueColourDot, bool>(nameof(IsSelected));

    /// <summary>The ring drawn round a selected dot.</summary>
    public static readonly StyledProperty<IBrush?> RingBrushProperty =
        AvaloniaProperty.Register<CueColourDot, IBrush?>(nameof(RingBrush));

    // Cached fill, retoned when the colour or palette changes.
    private readonly SolidColorBrush _fill = new();

    static CueColourDot()
    {
        AffectsRender<CueColourDot>(ColourProperty, PaletteProperty, IsSelectedProperty, RingBrushProperty);
    }

    public CueColour Colour { get => GetValue(ColourProperty); set => SetValue(ColourProperty, value); }
    public WaveformPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public bool IsSelected { get => GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    public IBrush? RingBrush { get => GetValue(RingBrushProperty); set => SetValue(RingBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Palette is not { Cues.Count: > 0 } palette) return;
        _fill.Color = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var centre = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var r = size / 2;
        if (IsSelected && RingBrush is { } ring)
        {
            context.DrawEllipse(null, new Pen(ring, RingThickness), centre, r - RingThickness / 2, r - RingThickness / 2);
            r -= RingThickness + 1;
        }
        context.DrawEllipse(_fill, null, centre, r, r);
    }
}
