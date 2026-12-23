using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Sholto.Data.Decks;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>The two songs of an open join on one bar axis: the outgoing one above, the incoming one below, each dark where
/// it is not playing, with the window, its fade and its two handles over both. It draws a <see cref="JoinPicture"/> and
/// says where a handle is dragged; it decides nothing.</summary>
public sealed class JoinCanvas : Control
{
    private const double Overhang = 4;            // the window's edges reach past the songs, above and below
    private const double SectionHeight = 4;
    private const double SongGap = 6;
    private const double HandleWidth = 14;
    private const double HandleHeight = 26;
    private const double HandleReach = 10;        // how near an edge the pointer grabs it
    private const double EdgeWidth = 3;
    private const int FadeSteps = 8;

    public static readonly StyledProperty<JoinPicture?> PictureProperty = AvaloniaProperty.Register<JoinCanvas, JoinPicture?>(nameof(Picture));
    public static readonly StyledProperty<MinimapPalette?> PaletteProperty = AvaloniaProperty.Register<JoinCanvas, MinimapPalette?>(nameof(Palette));
    public static readonly StyledProperty<WaveformPalette?> WaveformPaletteProperty = AvaloniaProperty.Register<JoinCanvas, WaveformPalette?>(nameof(WaveformPalette));
    public static readonly StyledProperty<IWaveformStyleStrategy?> StyleStrategyProperty = AvaloniaProperty.Register<JoinCanvas, IWaveformStyleStrategy?>(nameof(StyleStrategy));

    /// <summary>The outgoing song's fade.</summary>
    public static readonly StyledProperty<IBrush?> OutgoingBrushProperty = AvaloniaProperty.Register<JoinCanvas, IBrush?>(nameof(OutgoingBrush));

    /// <summary>The incoming song's fade.</summary>
    public static readonly StyledProperty<IBrush?> IncomingBrushProperty = AvaloniaProperty.Register<JoinCanvas, IBrush?>(nameof(IncomingBrush));

    private readonly JoinWave _fromWave;
    private readonly JoinWave _toWave;
    private readonly Cursor _resize = new(StandardCursorType.SizeWestEast);

    // Retoned in place when the palette changes.
    private readonly SolidColorBrush _backdrop = new();
    private readonly SolidColorBrush _silent = new();
    private readonly SolidColorBrush _phraseLine = new();
    private readonly SolidColorBrush _windowFill = new();
    private readonly SolidColorBrush _windowEdge = new();

    private bool _dragging;
    private double _grabbedAt;   // from the edge to the pointer

    static JoinCanvas()
    {
        AffectsRender<JoinCanvas>(PictureProperty, PaletteProperty, WaveformPaletteProperty, StyleStrategyProperty, OutgoingBrushProperty, IncomingBrushProperty);
        PaletteProperty.Changed.AddClassHandler<JoinCanvas>((canvas, _) => canvas.Retone());
    }

    public JoinCanvas()
    {
        var renderer = new MinimapRenderer(new MinimapPeakDownsampler(), new MinimapGeometry(), new MinimapPhraseLines(), new MinimapSectionLabels());
        _fromWave = new JoinWave(renderer, InvalidateVisual);
        _toWave = new JoinWave(renderer, InvalidateVisual);
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.LowQuality);
    }

    public event Action<JoinHandle>? HandleGrabbed;

    /// <summary>Where the dragged edge should be, in bars from the left of the picture; true while ALT frees it from the phrase lines.</summary>
    public event Action<double, bool>? HandleDragged;
    public event Action? HandleReleased;

    /// <summary>The drag was taken away before the button came up.</summary>
    public event Action? HandleLost;

    public JoinPicture? Picture { get => GetValue(PictureProperty); set => SetValue(PictureProperty, value); }
    public MinimapPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public WaveformPalette? WaveformPalette { get => GetValue(WaveformPaletteProperty); set => SetValue(WaveformPaletteProperty, value); }
    public IWaveformStyleStrategy? StyleStrategy { get => GetValue(StyleStrategyProperty); set => SetValue(StyleStrategyProperty, value); }
    public IBrush? OutgoingBrush { get => GetValue(OutgoingBrushProperty); set => SetValue(OutgoingBrushProperty, value); }
    public IBrush? IncomingBrush { get => GetValue(IncomingBrushProperty); set => SetValue(IncomingBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        double width = Bounds.Width, height = Bounds.Height - 2 * Overhang;
        if (Palette is not { } palette || width <= 0 || height <= 0) return;
        context.FillRectangle(_backdrop, new Rect(0, Overhang, width, height));
        if (Picture is not { AxisBars: > 0 } picture) return;

        double half = (height - SongGap) / 2, waveHeight = half - SectionHeight - 1;
        var upper = new Rect(0, Overhang + SectionHeight + 1, width, waveHeight);
        var lower = new Rect(0, Overhang + half + SongGap, width, waveHeight);
        var rows = (int)Math.Round(waveHeight * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1));
        _fromWave.Want(picture.FromWave, palette, WaveformPalette, StyleStrategy, rows);
        _toWave.Want(picture.ToWave, palette, WaveformPalette, StyleStrategy, rows);

        using (context.PushClip(new Rect(0, Overhang, width, height)))
        {
            if (picture.From is { } from) DrawSong(context, _fromWave, from, picture.AxisFromBar, picture.AxisBars, upper, Overhang, palette);
            if (picture.To is { } to) DrawSong(context, _toWave, to, picture.AxisToBar, picture.AxisBars, lower, Overhang + height - SectionHeight, palette);
        }
        if (picture.HasWindow) DrawWindow(context, picture, upper, lower, height);
    }

    private void DrawSong(DrawingContext context, JoinWave wave, SongProfile song, int firstBar, int bars, Rect area, double sectionsTop, MinimapPalette palette)
    {
        double perBar = area.Width / bars;
        wave.Draw(context, song, firstBar, bars, area);

        foreach (var section in song.Sections)
        {
            double left = (section.StartBar - firstBar) * perBar, right = left + section.Bars * perBar - 1;
            if (right <= 0 || left >= area.Width) continue;
            // A neutral section is quieter, as on the minimap.
            var colour = palette.For(section.Kind).WithOpacity(section.Kind == DeckSectionKind.Section ? 0.33 : 1);
            context.FillRectangle(new ImmutableSolidColorBrush(colour), new Rect(left, sectionsTop, right - left, SectionHeight));
        }

        if (song.PhraseGrid.PhraseBars <= 0) return;
        for (int bar = song.PhraseGrid.PhaseBar; bar <= Math.Min(song.TotalBars, firstBar + bars); bar += song.PhraseGrid.PhraseBars)
            if (bar >= firstBar) context.FillRectangle(_phraseLine, new Rect((bar - firstBar) * perBar, area.Y, 1, area.Height));
    }

    private void DrawWindow(DrawingContext context, JoinPicture picture, Rect upper, Rect lower, double height)
    {
        var (left, right) = Edges(picture);
        double width = Bounds.Width;
        context.FillRectangle(_silent, new Rect(right, upper.Y, Math.Max(0, width - right), upper.Height));   // the outgoing song is over
        context.FillRectangle(_silent, new Rect(0, lower.Y, Math.Max(0, left), lower.Height));                 // the incoming one has not begun
        context.FillRectangle(_windowFill, new Rect(left, Overhang, right - left, height));

        DrawFade(context, new Rect(left, upper.Y + 5, right - left, upper.Height - 13), picture.Style, OutgoingBrush, rising: false);
        DrawFade(context, new Rect(left, lower.Y + 6, right - left, lower.Height - 17), picture.Style, IncomingBrush, rising: true);

        foreach (var x in (double[])[left, right])
        {
            context.FillRectangle(_windowEdge, new Rect(x - EdgeWidth / 2, 0, EdgeWidth, Bounds.Height));
            var grip = new Rect(x - HandleWidth / 2, Overhang + (height - HandleHeight) / 2, HandleWidth, HandleHeight);
            context.DrawRectangle(_windowEdge, null, grip, 4, 4);
            context.FillRectangle(_backdrop, new Rect(x - 3, grip.Center.Y - 6, 1.6, 12));
            context.FillRectangle(_backdrop, new Rect(x + 1.4, grip.Center.Y - 6, 1.6, 12));
        }
    }

    /// <summary>A blend goes in even steps, a cut in one, halfway. Both end where they lead to.</summary>
    private void DrawFade(DrawingContext context, Rect area, JoinStyle style, IBrush? brush, bool rising)
    {
        if (brush is null) return;
        int steps = style == JoinStyle.Cut ? 1 : FadeSteps;
        var line = new StreamGeometry();
        using (var pen = line.Open())
        {
            double Level(int step) => rising ? area.Bottom - area.Height * step / steps : area.Y + area.Height * step / steps;
            pen.BeginFigure(new Point(area.X, Level(0)), isFilled: false);
            for (int step = 1; step <= steps; step++)
            {
                double x = area.X + area.Width * (step - 0.5) / steps;
                pen.LineTo(new Point(x, Level(step - 1)));
                pen.LineTo(new Point(x, Level(step)));
            }
            pen.LineTo(new Point(area.Right, Level(steps)));
            pen.EndFigure(false);
        }
        context.DrawGeometry(null, new Pen(brush, 2.5), line);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || HandleAt(e.GetPosition(this).X) is not { } grabbed) return;
        _dragging = true;
        _grabbedAt = e.GetPosition(this).X - grabbed.X;
        e.Pointer.Capture(this);
        e.Handled = true;
        HandleGrabbed?.Invoke(grabbed.Handle);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        double x = e.GetPosition(this).X;
        if (!_dragging)
        {
            Cursor = HandleAt(x) is null ? null : _resize;
            return;
        }
        if (Picture is { } picture && Bounds.Width > 0)
            HandleDragged?.Invoke((x - _grabbedAt) / Bounds.Width * picture.AxisBars, e.KeyModifiers.HasFlag(KeyModifiers.Alt));
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging) return;
        _dragging = false;
        e.Handled = true;
        HandleReleased?.Invoke();
        e.Pointer.Capture(null);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (!_dragging) return;
        _dragging = false;
        HandleLost?.Invoke();
    }

    /// <summary>The edge near <paramref name="x"/>, the nearer of the two, and where it is.</summary>
    private (JoinHandle Handle, double X)? HandleAt(double x)
    {
        if (Picture is not { HasWindow: true, AxisBars: > 0 } picture) return null;
        var (left, right) = Edges(picture);
        var nearest = Math.Abs(x - left) < Math.Abs(x - right) ? (Handle: JoinHandle.Start, X: left) : (Handle: JoinHandle.End, X: right);
        return Math.Abs(x - nearest.X) <= HandleReach ? nearest : null;
    }

    private (double Left, double Right) Edges(JoinPicture picture)
    {
        double perBar = Bounds.Width / picture.AxisBars;
        double left = (picture.Window.FromBar - picture.AxisFromBar) * perBar;
        return (left, left + picture.Window.LengthBars * perBar);
    }

    private void Retone()
    {
        if (Palette is not { } palette) return;
        _backdrop.Color = palette.Backdrop;
        _silent.Color = palette.Backdrop.WithOpacity(0.7);
        _phraseLine.Color = palette.Label.WithOpacity(0.28);
        _windowFill.Color = palette.Transition.WithOpacity(0.2);
        _windowEdge.Color = palette.Transition;
    }
}
