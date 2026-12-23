using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>Where the playing song is, over its strip: the part behind the playhead dims. Draws nothing without a
/// <see cref="Position"/> or before its palette arrives.</summary>
public sealed class SetPlayhead : Control
{
    private const double LineWidth = 2.5;
    private const double ShadeOpacity = 0.5;
    private const double LineOverhang = 2;   // the line stands out above and below the shade

    public static readonly StyledProperty<double?> PositionProperty = AvaloniaProperty.Register<SetPlayhead, double?>(nameof(Position));
    public static readonly StyledProperty<MinimapPalette?> PaletteProperty = AvaloniaProperty.Register<SetPlayhead, MinimapPalette?>(nameof(Palette));
    public static readonly StyledProperty<IBrush?> ShadeProperty = AvaloniaProperty.Register<SetPlayhead, IBrush?>(nameof(Shade));

    private readonly SolidColorBrush _line = new();

    static SetPlayhead() => AffectsRender<SetPlayhead>(PositionProperty, PaletteProperty, ShadeProperty);

    /// <summary>The playhead as a fraction of the song, 0 to 1; null draws nothing.</summary>
    public double? Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    public MinimapPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }

    public IBrush? Shade { get => GetValue(ShadeProperty); set => SetValue(ShadeProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Position is not { } position || Palette is not { } palette) return;
        var x = Math.Clamp(position, 0, 1) * Bounds.Width;
        if (Shade is { } shade)
        {
            using var _ = context.PushOpacity(ShadeOpacity);
            context.FillRectangle(shade, new Rect(0, LineOverhang, x, Math.Max(0, Bounds.Height - 2 * LineOverhang)));
        }
        _line.Color = palette.Playhead;
        context.FillRectangle(_line, new Rect(x - LineWidth / 2, 0, LineWidth, Bounds.Height));
    }
}
