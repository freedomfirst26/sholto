using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>A 24x24 icon filled with one of the theme's eight cue colours (from the bound waveform palette), scaled to the
/// control: a memory cue's flag or a saved loop's ring. Draws nothing until its palette arrives.</summary>
public sealed class CueColourGlyph : Control
{
    private const double IconSize = 24;

    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<CueColourGlyph, Geometry?>(nameof(Data));

    public static readonly StyledProperty<CueColour> ColourProperty =
        AvaloniaProperty.Register<CueColourGlyph, CueColour>(nameof(Colour));

    public static readonly StyledProperty<WaveformPalette?> PaletteProperty =
        AvaloniaProperty.Register<CueColourGlyph, WaveformPalette?>(nameof(Palette));

    private readonly SolidColorBrush _fill = new();

    static CueColourGlyph() => AffectsRender<CueColourGlyph>(DataProperty, ColourProperty, PaletteProperty);

    public Geometry? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }
    public CueColour Colour { get => GetValue(ColourProperty); set => SetValue(ColourProperty, value); }
    public WaveformPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Data is not { } data || Palette is not { Cues.Count: > 0 } palette) return;
        _fill.Color = palette.Cues[Math.Clamp((int)Colour, 0, palette.Cues.Count - 1)];
        using (context.PushTransform(Matrix.CreateScale(Bounds.Width / IconSize, Bounds.Height / IconSize)))
            context.DrawGeometry(_fill, null, data);
    }
}
