using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>A whole song in a set row: its sections as a coloured line, its waveform, the window of each of its two joins,
/// and the ends that are never played dimmed. A song with no analysis shows a plain line. Its DataContext is the row.
/// The still picture comes from the row's <see cref="ISongOverviewCache"/>; only the windows are drawn here, so moving a
/// join draws no waveform again. It draws nothing until its palettes arrive.</summary>
public partial class SetSongStrip : UserControl
{
    private const double WindowOpacity = 0.36;
    private const double UnplayedOpacity = 0.28;
    private const double EdgeWidth = 2.5;

    public static readonly StyledProperty<MinimapPalette?> PaletteProperty =
        AvaloniaProperty.Register<SetSongStrip, MinimapPalette?>(nameof(Palette));

    public static readonly StyledProperty<WaveformPalette?> WaveformPaletteProperty =
        AvaloniaProperty.Register<SetSongStrip, WaveformPalette?>(nameof(WaveformPalette));

    /// <summary>How the wave is drawn (3-BAND, RGB): the decks' choice.</summary>
    public static readonly StyledProperty<IWaveformStyleStrategy?> StyleStrategyProperty =
        AvaloniaProperty.Register<SetSongStrip, IWaveformStyleStrategy?>(nameof(StyleStrategy));

    // Forced field initialiser: this control is created by XAML.
    private readonly IMinimapGeometry _geometry = new MinimapGeometry();
    private readonly SolidColorBrush _window = new();
    private readonly SolidColorBrush _edge = new();
    private SetSongRowViewModel? _row;
    private bool _attached;
    private SetSongStripLook? _look;

    public SetSongStrip()
    {
        InitializeComponent();
        // The picture is one pixel per device pixel; never smooth it.
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public MinimapPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public WaveformPalette? WaveformPalette { get => GetValue(WaveformPaletteProperty); set => SetValue(WaveformPaletteProperty, value); }
    public IWaveformStyleStrategy? StyleStrategy { get => GetValue(StyleStrategyProperty); set => SetValue(StyleStrategyProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PaletteProperty && Palette is { } palette)
        {
            _window.Color = palette.Transition.WithOpacity(WindowOpacity);
            _edge.Color = palette.Transition.WithOpacity(1);
        }
        if (change.Property == PaletteProperty || change.Property == WaveformPaletteProperty || change.Property == StyleStrategyProperty)
            LookAgain();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Follow();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Follow();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        Follow();
        base.OnDetachedFromVisualTree(e);
    }

    /// <summary>Listens to the row only while on screen, so a row never keeps a dropped strip alive.</summary>
    private void Follow()
    {
        if (_row is { } old)
        {
            old.PropertyChanged -= OnRowChanged;
            old.Overviews.PictureReady -= OnPictureReady;
        }
        _row = _attached ? DataContext as SetSongRowViewModel : null;
        if (_row is { } row)
        {
            row.PropertyChanged += OnRowChanged;
            row.Overviews.PictureReady += OnPictureReady;
        }
        LookAgain();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => LookAgain();

    private void OnPictureReady(Guid trackId)
    {
        if (_row?.Song.TrackId == trackId) InvalidateVisual();
    }

    private void LookAgain()
    {
        _look = null;
        InvalidateVisual();
    }

    /// <summary>The song's picture for this size and look. Costs nothing when neither changed.</summary>
    internal WriteableBitmap? CurrentPicture()
    {
        if (_row is not { IsAnalysed: true } row || Palette is not { } palette || WaveformPalette is not { } waveform || StyleStrategy is not { } style)
            return null;
        double scale = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        int width = (int)Math.Round(Bounds.Width * scale), height = (int)Math.Round(Bounds.Height * scale);
        if (width <= 0 || height <= 0) return null;
        if (_look is null || _look.PixelWidth != width || _look.PixelHeight != height || _look.Scale != scale)
            _look = new SetSongStripLook(row.Song, palette, waveform, style, width, height, scale);
        return row.Overviews.Picture(_look);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (CurrentPicture() is not { } picture || _row is not { } row) return;

        double width = Bounds.Width, scale = _look!.Scale;
        var windows = new SetSongStripWindows(row.Song, row.Arriving, row.Join?.Join, width, _geometry);
        // Whole device pixels, so the picture's three parts meet without a seam.
        double from = Snap(windows.PlayedFrom, scale), to = Snap(windows.PlayedTo, scale);
        using (context.PushOpacity(UnplayedOpacity))
        {
            DrawPart(context, picture, 0, from);
            DrawPart(context, picture, to, width);
        }
        DrawPart(context, picture, from, to);

        if (windows.In is { } entering)
        {
            context.FillRectangle(_window, new Rect(from, 0, Snap(entering.Right, scale) - from, Bounds.Height));
            context.FillRectangle(_edge, new Rect(from, 0, EdgeWidth, Bounds.Height));
        }
        if (windows.Out is { } leaving)
        {
            double left = Snap(leaving.Left, scale), right = Snap(leaving.Right, scale);
            context.FillRectangle(_window, new Rect(left, 0, right - left, Bounds.Height));
            context.FillRectangle(_edge, new Rect(right - EdgeWidth, 0, EdgeWidth, Bounds.Height));
        }
    }

    private double Snap(double x, double scale) => Math.Round(x * scale) / scale;

    /// <summary>The same part of the picture as of the strip. While a new size is being drawn, the last one stretches.</summary>
    private void DrawPart(DrawingContext context, Bitmap picture, double from, double to)
    {
        if (to <= from) return;
        double across = picture.PixelSize.Width / Bounds.Width;
        context.DrawImage(picture, new Rect(from * across, 0, (to - from) * across, picture.PixelSize.Height), new Rect(from, 0, to - from, Bounds.Height));
    }
}
