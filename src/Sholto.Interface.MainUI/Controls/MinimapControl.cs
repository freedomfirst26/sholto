using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Sholto.Data;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Stationary whole-song map, "band overview": a 14-DIP label row (section names over a coloured underline
/// per section, "DROP 16": kind and bars) above a 50-DIP body that is the whole track in the deck's waveform style (3-BAND or RGB,
/// the same <see cref="IWaveformStyleStrategy"/> as the main waveform), squeezed to the strip's width over a
/// faint tint of each section's colour, phrase gaps cut through the underline every 8, 16 and 32 bars, and dividers at the
/// section boundaries. Sections sit in bars, placed on the strip through the bar grid. Display-only: transport is
/// controller-only (platter, CUE, Shift + CUE).
///
/// The still picture is baked on a background task (<see cref="IMinimapRenderer"/>), posted back to the UI thread, and re-baked only when the track, its
/// sections, the strip's pixel size or scale, the minimap palette, or the style or the colours it bakes
/// change; a frame blits it and draws the moving parts over it from cached brushes: the played part
/// dimmed, the loop, cue markers, and the playhead.
///
/// Plain <see cref="DrawingContext"/> primitives. A control created from XAML draws nothing until its
/// palette arrives.
/// </summary>
public sealed class MinimapControl : Control
{
    private const double MarkerHalfWidth = 4;
    private const double MarkerHeight = MemoryMarkMetrics.MinimapCueHeight;
    private const double HotCueLineWidth = 2;
    private const double HotCueTabWidth = 14;
    private const double HotCueTabHeight = 13;
    private const double HotCueTabRadius = 2;
    private const double HotCueNumberSize = 11;
    private const double HotCueLabelSize = 12;
    private const double HotCueLabelMaxWidth = 96;
    private const double HotCueLabelPad = 3;
    private const double HotCueLabelGap = 2;
    private const int HotCueLabelRows = 3;
    private const double HotCueLabelChipAlpha = 0.85;
    private const double SavedLoopBarHeight = MemoryMarkMetrics.MinimapLoopBarHeight;
    private const double InactiveLoopAlpha = 0.5;

    // Avalonia constructs this control from XAML with no constructor arguments
    // (see WaveformControl's matching field doc) — instance fields, not static type-name calls.
    private readonly IMinimapGeometry _geometry = new MinimapGeometry();
    // Forced field initialisers (XAML-created control): the draw-time clock, and the extrapolator that carries the playhead between audio stamps.
    private readonly IMonotonicClock _clock = new StopwatchMonotonicClock();
    private readonly PlayheadExtrapolator _extrapolator;
    private TopLevel? _frameTopLevel;
    private bool _frameLoopRunning;
    // Forced field initialisers (XAML-created control): finding the memory glyph under the mouse, and the click/drag state.
    private readonly IMemoryHitTester _hitTester = new MemoryHitTester(new MinimapGeometry());
    private readonly MemoryPointerGesture _gesture = new();
    private Avalonia.Input.Cursor? _handCursor;

    /// <summary>The sections in bars; with <see cref="BarPeriodSec"/> they place the blocks on the strip.</summary>
    public static readonly StyledProperty<IReadOnlyList<DeckSection>?> SectionsProperty =
        AvaloniaProperty.Register<MinimapControl, IReadOnlyList<DeckSection>?>(nameof(Sections));

    /// <summary>Where the phrase gaps in the underline strip fall: every <c>PhraseBars</c> bars from <c>PhaseBar</c>.</summary>
    public static readonly StyledProperty<DeckPhraseGrid> PhraseGridProperty =
        AvaloniaProperty.Register<MinimapControl, DeckPhraseGrid>(nameof(PhraseGrid), new DeckPhraseGrid(0, 8));

    /// <summary>Time of bar 0 in seconds.</summary>
    public static readonly StyledProperty<double> FirstDownbeatSecProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(FirstDownbeatSec));

    /// <summary>Seconds per bar; 0 when the track has no grid.</summary>
    public static readonly StyledProperty<double> BarPeriodSecProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(BarPeriodSec));

    public static readonly StyledProperty<WaveformPeaks?> PeaksProperty =
        AvaloniaProperty.Register<MinimapControl, WaveformPeaks?>(nameof(Peaks));

    public static readonly StyledProperty<double> PlayPositionProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(PlayPosition));

    /// <summary>The deck's memory cues and saved loops: each memory cue a small down-triangle in its colour on
    /// the top edge, each saved loop a bar in its colour on the bottom edge (dim unless it is the active loop).</summary>
    public static readonly StyledProperty<MemoryPoint[]?> MemoryPointsProperty =
        AvaloniaProperty.Register<MinimapControl, MemoryPoint[]?>(nameof(MemoryPoints));

    /// <summary>The deck's hot cues, each a small up-triangle in its colour on the bottom edge.</summary>
    public static readonly StyledProperty<HotCue[]?> HotCuesProperty =
        AvaloniaProperty.Register<MinimapControl, HotCue[]?>(nameof(HotCues));

    /// <summary>The deck's cue point in seconds (the transport CUE button's), drawn as a flag in the cue-point colour; null draws nothing.</summary>
    public static readonly StyledProperty<double?> CuePointSecProperty =
        AvaloniaProperty.Register<MinimapControl, double?>(nameof(CuePointSec));

    public static readonly StyledProperty<double?> LoopStartSecProperty =
        AvaloniaProperty.Register<MinimapControl, double?>(nameof(LoopStartSec));

    public static readonly StyledProperty<double?> LoopEndSecProperty =
        AvaloniaProperty.Register<MinimapControl, double?>(nameof(LoopEndSec));

    /// <summary>The phrase line of a queued or running transition, in this deck's seconds; with
    /// <see cref="TransitionEndSec"/> it draws a bracket in the transition colour (a line when the two are equal). Null
    /// draws nothing.</summary>
    public static readonly StyledProperty<double?> TransitionLineSecProperty =
        AvaloniaProperty.Register<MinimapControl, double?>(nameof(TransitionLineSec));

    /// <summary>The end of the transition window in this deck's seconds; null or not after the line draws only the line.</summary>
    public static readonly StyledProperty<double?> TransitionEndSecProperty =
        AvaloniaProperty.Register<MinimapControl, double?>(nameof(TransitionEndSec));

    public static readonly StyledProperty<MinimapPalette?> PaletteProperty =
        AvaloniaProperty.Register<MinimapControl, MinimapPalette?>(nameof(Palette));

    /// <summary>The deck waveform's palette: the wave's colours, and the marker and loop colours.</summary>
    public static readonly StyledProperty<WaveformPalette?> WaveformPaletteProperty =
        AvaloniaProperty.Register<MinimapControl, WaveformPalette?>(nameof(WaveformPalette));

    /// <summary>How the wave is drawn (3-BAND, RGB), bound to the same resource as the main waveform's.</summary>
    public static readonly StyledProperty<IWaveformStyleStrategy?> StyleStrategyProperty =
        AvaloniaProperty.Register<MinimapControl, IWaveformStyleStrategy?>(nameof(StyleStrategy));

    // Cached live paint, retoned in place when the palettes change.
    private readonly SolidColorBrush _backdrop = new();
    private readonly SolidColorBrush _played = new();
    private readonly SolidColorBrush _playhead = new();
    private readonly SolidColorBrush _playheadHalo = new();
    private readonly SolidColorBrush _cuePoint = new();
    private readonly SolidColorBrush _loopFill = new();
    private readonly SolidColorBrush _loopEdge = new();
    private readonly SolidColorBrush _transitionFill = new();
    private readonly SolidColorBrush _transitionEdge = new();
    private readonly StreamGeometry _markerShape = new();
    // Hot cue drawing: a dark brush for the outline/halo/on-colour digits and the label chips, plus text cached per cue
    // (rebuilt only when the cues or palette change, never per frame).
    private readonly SolidColorBrush _hotCueDark = new();
    private readonly SolidColorBrush _hotCueChip = new();
    private readonly SolidColorBrush _hotCueLabelText = new();
    private readonly Pen _hotCueOutline;
    private FormattedText[] _padNumbers = [];
    private Geometry?[] _padNumberShapes = [];
    private HotCue[]? _labelCues;
    private HotCue[] _labelOrder = [];
    private FormattedText[] _labelTexts = [];
    private Geometry?[] _labelShapes = [];
    private bool _labelsStale = true;
    // One brush per cue colour (index = CueColour), full and dimmed, retoned when the waveform palette changes.
    private SolidColorBrush[] _cueBrushes = [];
    private SolidColorBrush[] _dimCueBrushes = [];

    // The picture on screen, and what the strip's size and scale are now. Bakes run off the UI thread, so
    // the picture can trail the request: until a new one lands the last one is drawn, stretched to fit.
    private WriteableBitmap? _baked;
    private Rect _bakedSource;
    private bool _dirty = true;
    private int _wantedPixelWidth, _wantedPixelHeight;
    private double _wantedScale = 1;
    private WaveformPalette? _bakedWaveformPalette;
    private double _trackSecs;

    // Bake bookkeeping, UI thread only: one bake in flight at a time, the newest request waits behind it,
    // and a result applies only if no newer request has been made since it started.
    private int _generation;
    private bool _bakeInFlight;
    private BakeRequest? _pendingRequest;

    private sealed record BakeRequest(
        int Generation, WaveformPeaks Peaks, MinimapStructure? Structure, MinimapPalette Palette,
        WaveformPalette Waveform, IWaveformStyleStrategy Style, int PixelWidth, int PixelHeight, double Scale);

    public static readonly StyledProperty<long> AnchorTicksProperty =
        AvaloniaProperty.Register<MinimapControl, long>(nameof(AnchorTicks));

    public static readonly StyledProperty<bool> IsAdvancingProperty =
        AvaloniaProperty.Register<MinimapControl, bool>(nameof(IsAdvancing));

    public static readonly StyledProperty<double> PlayRatePerSecProperty =
        AvaloniaProperty.Register<MinimapControl, double>(nameof(PlayRatePerSec));

    /// <summary>Monotonic ticks at which <see cref="PlayPosition"/> was true.</summary>
    public long AnchorTicks { get => GetValue(AnchorTicksProperty); set => SetValue(AnchorTicksProperty, value); }

    /// <summary>The playhead moves on its own: redraw every frame with the playhead extrapolated to the draw instant.</summary>
    public bool IsAdvancing { get => GetValue(IsAdvancingProperty); set => SetValue(IsAdvancingProperty, value); }

    public double PlayRatePerSec { get => GetValue(PlayRatePerSecProperty); set => SetValue(PlayRatePerSecProperty, value); }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _frameTopLevel = TopLevel.GetTopLevel(this);
        StartFrameLoop();
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        _frameTopLevel = null;
        _frameLoopRunning = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void StartFrameLoop()
    {
        if (_frameLoopRunning || !IsAdvancing || _frameTopLevel is null) return;
        _frameLoopRunning = true;
        _frameTopLevel.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan _)
    {
        _frameLoopRunning = false;
        if (!IsAdvancing || _frameTopLevel is null) return;
        InvalidateVisual();
        StartFrameLoop();
    }

    static MinimapControl()
    {
        IsAdvancingProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.StartFrameLoop());
        AffectsRender<MinimapControl>(PlayPositionProperty, MemoryPointsProperty, HotCuesProperty, CuePointSecProperty,
            LoopStartSecProperty, LoopEndSecProperty, TransitionLineSecProperty, TransitionEndSecProperty,
            PaletteProperty, WaveformPaletteProperty);
        PeaksProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.OnPeaksChanged());
        SectionsProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.Invalidate());
        PhraseGridProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.Invalidate());
        FirstDownbeatSecProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.Invalidate());
        BarPeriodSecProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.Invalidate());
        PaletteProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.OnPaletteChanged());
        WaveformPaletteProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.OnWaveformPaletteChanged());
        StyleStrategyProperty.Changed.AddClassHandler<MinimapControl>((c, _) => c.Invalidate());
    }

    public MinimapControl()
    {
        var tuning = new PlayheadExtrapolationOptions();
        _extrapolator = new PlayheadExtrapolator(tuning.MaxExtrapolationSec, tuning.JumpSec, _clock.Frequency);
        // Transport stays controller-only: only presses on a memory cue's triangle or a saved loop's bar are taken
        // (click = call, drag = move, right-click = menu); every other press falls through, unhandled.
        // The baked picture is already one pixel per device pixel; never smooth it.
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        using (var ctx = _markerShape.Open())
        {
            ctx.BeginFigure(new Point(-MarkerHalfWidth, 0), true);
            ctx.LineTo(new Point(MarkerHalfWidth, 0));
            ctx.LineTo(new Point(0, MarkerHeight));
            ctx.EndFigure(true);
        }
        _hotCueOutline = new Pen(_hotCueDark, 1);
    }

    public IReadOnlyList<DeckSection>? Sections { get => GetValue(SectionsProperty); set => SetValue(SectionsProperty, value); }
    public DeckPhraseGrid PhraseGrid { get => GetValue(PhraseGridProperty); set => SetValue(PhraseGridProperty, value); }
    public double FirstDownbeatSec { get => GetValue(FirstDownbeatSecProperty); set => SetValue(FirstDownbeatSecProperty, value); }
    public double BarPeriodSec { get => GetValue(BarPeriodSecProperty); set => SetValue(BarPeriodSecProperty, value); }
    public WaveformPeaks? Peaks { get => GetValue(PeaksProperty); set => SetValue(PeaksProperty, value); }
    public double PlayPosition { get => GetValue(PlayPositionProperty); set => SetValue(PlayPositionProperty, value); }
    public MemoryPoint[]? MemoryPoints { get => GetValue(MemoryPointsProperty); set => SetValue(MemoryPointsProperty, value); }
    public HotCue[]? HotCues { get => GetValue(HotCuesProperty); set => SetValue(HotCuesProperty, value); }
    public double? CuePointSec { get => GetValue(CuePointSecProperty); set => SetValue(CuePointSecProperty, value); }
    public double? LoopStartSec { get => GetValue(LoopStartSecProperty); set => SetValue(LoopStartSecProperty, value); }
    public double? LoopEndSec { get => GetValue(LoopEndSecProperty); set => SetValue(LoopEndSecProperty, value); }
    public double? TransitionLineSec { get => GetValue(TransitionLineSecProperty); set => SetValue(TransitionLineSecProperty, value); }
    public double? TransitionEndSec { get => GetValue(TransitionEndSecProperty); set => SetValue(TransitionEndSecProperty, value); }
    public MinimapPalette? Palette { get => GetValue(PaletteProperty); set => SetValue(PaletteProperty, value); }
    public WaveformPalette? WaveformPalette { get => GetValue(WaveformPaletteProperty); set => SetValue(WaveformPaletteProperty, value); }
    public IWaveformStyleStrategy? StyleStrategy { get => GetValue(StyleStrategyProperty); set => SetValue(StyleStrategyProperty, value); }

    /// <summary>The renderer; replaceable so a test can count or stub bakes. XAML cannot inject, so it
    /// defaults to the real one.</summary>
    internal IMinimapRenderer Renderer { get; set; } = new MinimapRenderer(
        new MinimapPeakDownsampler(), new MinimapGeometry(), new MinimapPhraseLines(), new MinimapSectionLabels());

    /// <summary>Device pixels per DIP, when a test has no window to take it from.</summary>
    internal double? ScaleOverride { get; set; }

    /// <summary>How many bakes have completed (applied or dropped as stale).</summary>
    internal int BakeCount { get; private set; }

    /// <summary>True from a bake starting until its result has been posted back and handled.</summary>
    internal bool BakeInFlight => _bakeInFlight;

    /// <summary>How a finished bake is handed to the UI thread; replaceable so a test can run it itself.</summary>
    internal Action<Action> Post { get; set; } = work => Dispatcher.UIThread.Post(work);

    /// <summary>The baked picture's size in device pixels, or default when nothing is baked.</summary>
    internal PixelSize BakedPixelSize => _baked?.PixelSize ?? default;

    internal WriteableBitmap? BakedBitmap => _baked;

    private void OnPeaksChanged()
    {
        var pk = Peaks;
        _trackSecs = pk is { Min.Length: > 0 }
            ? pk.Min.Length * pk.SecondsPerPeak
            : 0;
        _baked = null;   // another track's picture must not stand in while this one bakes
        Invalidate();
    }

    private void Invalidate()
    {
        _dirty = true;
        InvalidateVisual();
    }

    private void OnPaletteChanged()
    {
        if (Palette is { } p)
        {
            _backdrop.Color = p.Backdrop;
            _played.Color = WithAlpha(p.Backdrop, 0.55);
            _playhead.Color = p.Playhead;
            _playheadHalo.Color = WithAlpha(p.Backdrop, 1);
            _hotCueDark.Color = WithAlpha(p.Backdrop, 1);
            _hotCueChip.Color = WithAlpha(p.Backdrop, HotCueLabelChipAlpha);
            _hotCueLabelText.Color = WithAlpha(p.Label, 1);
            _labelsStale = true;
            _transitionFill.Color = WithAlpha(p.Transition, 0.25);
            _transitionEdge.Color = WithAlpha(p.Transition, 1);
        }
        Invalidate();
    }

    // The wave only bakes the colours its style uses, so a theme that keeps them keeps the picture; the
    // marker and loop colours are live.
    private void OnWaveformPaletteChanged()
    {
        if (WaveformPalette is { } w)
        {
            if (_cueBrushes.Length != w.Cues.Count)
            {
                _cueBrushes = new SolidColorBrush[w.Cues.Count];
                _dimCueBrushes = new SolidColorBrush[w.Cues.Count];
                for (int i = 0; i < w.Cues.Count; i++) { _cueBrushes[i] = new SolidColorBrush(); _dimCueBrushes[i] = new SolidColorBrush(); }
            }
            for (int i = 0; i < w.Cues.Count; i++)
            {
                _cueBrushes[i].Color = WithAlpha(w.Cues[i], 1);
                _dimCueBrushes[i].Color = WithAlpha(w.Cues[i], InactiveLoopAlpha);
            }
            _cuePoint.Color = WithAlpha(w.CuePoint, 1);
            _loopFill.Color = WithAlpha(w.Loop, 0.3);
            _loopEdge.Color = WithAlpha(w.Loop, 1);
        }
        if (_bakedWaveformPalette is null || WaveformPalette is null || StyleStrategy is not { } style
            || !style.BakesSameColours(_bakedWaveformPalette, WaveformPalette))
            _dirty = true;
        InvalidateVisual();
    }

    private void BuildHotCueText(HotCue[] cues)
    {
        if (_padNumbers.Length == 0)
        {
            _padNumbers = new FormattedText[8];
            _padNumberShapes = new Geometry?[8];
            for (int i = 0; i < 8; i++)
                _padNumbers[i] = MakeText((i + 1).ToString(CultureInfo.InvariantCulture), HotCueNumberSize, _hotCueDark, FontWeight.Bold, 0);
            for (int i = 0; i < 8; i++) _padNumberShapes[i] = _padNumbers[i].BuildGeometry(default);
        }
        _labelOrder = [.. cues.OrderBy(c => c.PositionSec)];
        _labelTexts = new FormattedText[_labelOrder.Length];
        _labelShapes = new Geometry?[_labelOrder.Length];
        for (int i = 0; i < _labelOrder.Length; i++)
        {
            var c = _labelOrder[i];
            string text = string.IsNullOrWhiteSpace(c.Name) ? (c.Pad + 1).ToString(CultureInfo.InvariantCulture) : c.Name!;
            _labelTexts[i] = MakeText(text, HotCueLabelSize, _hotCueLabelText, FontWeight.SemiBold, HotCueLabelMaxWidth);
            _labelShapes[i] = _labelTexts[i].BuildGeometry(default);
        }
        _labelCues = cues;
        _labelsStale = false;
    }

    private FormattedText MakeText(string text, double size, IBrush brush, FontWeight weight, double maxWidth)
    {
        var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(Typeface.Default.FontFamily, FontStyle.Normal, weight), size, brush);
        if (maxWidth > 0) { t.MaxTextWidth = maxWidth; t.MaxTextHeight = size * 1.5; t.Trimming = TextTrimming.CharacterEllipsis; }
        return t;
    }

    // Hot cues: a full-height 2 px line in the cue colour (dark halo beneath), a 12x10 tab at the bottom holding the pad
    // number, and a label chip (name, else pad number) beside it, moved up a row when it would collide with a neighbour.
    private void DrawHotCues(DrawingContext context, HotCue[] cues, double w, double h)
    {
        if (!ReferenceEquals(cues, _labelCues) || _labelsStale) BuildHotCueText(cues);
        Span<double> rowRight = stackalloc double[HotCueLabelRows];
        rowRight.Fill(double.NegativeInfinity);
        double tabTop = h - HotCueTabHeight;
        for (int i = 0; i < _labelOrder.Length; i++)
        {
            var cue = _labelOrder[i];
            double hx = _geometry.XOfSeconds(cue.PositionSec, _trackSecs, w);
            var brush = CueBrush(cue.Colour, dim: false);
            context.FillRectangle(_hotCueDark, new Rect(hx - HotCueLineWidth / 2 - 1, 0, HotCueLineWidth + 2, h));
            context.FillRectangle(brush, new Rect(hx - HotCueLineWidth / 2, 0, HotCueLineWidth, h));

            double tx = Math.Clamp(hx - HotCueTabWidth / 2, 0, Math.Max(0, w - HotCueTabWidth));
            var tab = new Rect(tx + 0.5, tabTop - 0.5, HotCueTabWidth - 1, HotCueTabHeight);
            context.DrawRectangle(brush, _hotCueOutline, tab, HotCueTabRadius, HotCueTabRadius);
            if ((uint)cue.Pad < (uint)_padNumbers.Length)
            {
                var n = _padNumbers[cue.Pad];
                using (context.PushTransform(Matrix.CreateTranslation(tx + (HotCueTabWidth - n.Width) / 2, tabTop + (HotCueTabHeight - n.Height) / 2 - 0.5)))
                    context.DrawGeometry(_hotCueDark, null, _padNumberShapes[cue.Pad]);
            }

            var label = _labelTexts[i];
            double cw = label.Width + 2 * HotCueLabelPad, ch = label.Height + 2;
            double left = tx + HotCueTabWidth + HotCueLabelGap;
            if (left + cw > w) left = Math.Max(0, tx - HotCueLabelGap - cw);
            // Row 0 sits level with the tabs, so it must also clear the next cue's tab; higher rows are above the tabs.
            double nextTab = i + 1 < _labelOrder.Length
                ? Math.Clamp(_geometry.XOfSeconds(_labelOrder[i + 1].PositionSec, _trackSecs, w) - HotCueTabWidth / 2, 0, Math.Max(0, w - HotCueTabWidth))
                : double.PositiveInfinity;
            for (int r = 0; r < HotCueLabelRows; r++)
            {
                if (left <= rowRight[r] + HotCueLabelGap) continue;
                if (r == 0 && left < tx && left + cw > nextTab - HotCueLabelGap) continue;
                if (r == 0 && left >= tx && left + cw > nextTab - HotCueLabelGap) continue;
                double top = h - ch - r * (ch + 1) - 1;
                context.DrawRectangle(_hotCueChip, null, new Rect(left, top, cw, ch), 3, 3);
                using (context.PushTransform(Matrix.CreateTranslation(left + HotCueLabelPad, top + 1)))
                    context.DrawGeometry(_hotCueLabelText, null, _labelShapes[i]);
                rowRight[r] = left + cw;
                break;
            }
        }
    }

    private SolidColorBrush CueBrush(CueColour colour, bool dim)
    {
        var brushes = dim ? _dimCueBrushes : _cueBrushes;
        return brushes[Math.Clamp((int)colour, 0, brushes.Length - 1)];
    }

    private Color WithAlpha(Color c, double alpha) => Color.FromArgb((byte)Math.Round(alpha * 255), c.R, c.G, c.B);

    protected override Size MeasureOverride(Size availableSize)
    {
        double w = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;
        return new Size(w, MinimapMetrics.StripHeight);
    }

    /// <summary>Ask for a new still picture if anything it depends on changed since the last request. A frame
    /// that changed none of them only compares a few numbers; a changed one snapshots the inputs and bakes on
    /// a background task, and the finished bitmap is posted back to the UI thread.</summary>
    internal void EnsureBaked()
    {
        double scale = ScaleOverride ?? TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
        int pxW = (int)Math.Ceiling(Bounds.Width * scale);
        int pxH = (int)Math.Round(Bounds.Height * scale);
        if (!_dirty && pxW == _wantedPixelWidth && pxH == _wantedPixelHeight && scale == _wantedScale) return;
        _dirty = false;
        _wantedPixelWidth = pxW;
        _wantedPixelHeight = pxH;
        _wantedScale = scale;

        // Any bake already running is now stale: its result will be dropped.
        int generation = ++_generation;
        if (Peaks is not { Min.Length: > 0 } peaks || Palette is not { } palette
            || WaveformPalette is not { } waveform || StyleStrategy is not { } style)
        {
            _baked = null;
            _pendingRequest = null;
            return;
        }

        _pendingRequest = new BakeRequest(generation, peaks, Structure(), palette, waveform, style, pxW, pxH, scale);
        if (!_bakeInFlight) StartPendingBake();
    }

    private void StartPendingBake()
    {
        var request = _pendingRequest!;
        _pendingRequest = null;
        _bakeInFlight = true;
        var renderer = Renderer;
        var post = Post;
        Task.Run(() =>
        {
            WriteableBitmap? bitmap = null;
            try
            {
                using var image = renderer.Render(request.Peaks, request.Structure, request.Palette, request.Waveform,
                    request.Style, request.PixelWidth, request.PixelHeight, request.Scale);
                bitmap = image?.ToBitmap();
            }
            catch (Exception)
            {
                // A style that cannot draw these peaks leaves the strip on its backdrop, as a null bake does.
            }
            post(() => FinishBake(request, bitmap));
        });
    }

    private void FinishBake(BakeRequest request, WriteableBitmap? bitmap)
    {
        _bakeInFlight = false;
        BakeCount++;
        if (request.Generation == _generation)
        {
            _baked = bitmap;
            _bakedWaveformPalette = request.Waveform;
            if (bitmap is not null) _bakedSource = new Rect(0, 0, bitmap.PixelSize.Width, bitmap.PixelSize.Height);
            InvalidateVisual();
        }
        // else stale: a newer request exists, so this picture is dropped (left to the GC, as the
        // render thread may still hold the one it replaces).
        if (_pendingRequest is not null) StartPendingBake();
    }

    private MinimapStructure? Structure() =>
        Sections is { Count: > 0 } sections
            ? new MinimapStructure(sections, PhraseGrid, FirstDownbeatSec, BarPeriodSec)
            : null;

    public override void Render(DrawingContext context)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 0 || h <= 0) return;

        // No fallback palette: draw nothing until the bound Palette arrives.
        if (Palette is null) return;

        EnsureBaked();
        var strip = new Rect(0, 0, w, h);
        if (_baked is null)
        {
            context.FillRectangle(_backdrop, strip);
            return;
        }
        // Draw at exactly the baked size in device pixels (1:1, whatever the render scale). While a new bake
        // is on its way the last picture is stretched over the strip instead.
        bool exact = _baked.PixelSize.Width == _wantedPixelWidth && _baked.PixelSize.Height == _wantedPixelHeight;
        context.DrawImage(_baked, _bakedSource, exact
            ? new Rect(0, 0, _bakedSource.Width / _wantedScale, _bakedSource.Height / _wantedScale)
            : strip);

        double px = _geometry.X(_extrapolator.At(PlayPosition, AnchorTicks, PlayRatePerSec, IsAdvancing, _clock.Ticks), w);
        context.FillRectangle(_played, new Rect(0, 0, px, h));

        if (WaveformPalette is not null)
        {
            if (LoopStartSec is double loopStart && LoopEndSec is double loopEnd
                && _geometry.Region(loopStart, loopEnd, _trackSecs, w) is { } loop)
            {
                context.FillRectangle(_loopFill, new Rect(loop.Left, 0, loop.Width, h));
                context.FillRectangle(_loopEdge, new Rect(loop.Left, 0, 1, h));
                context.FillRectangle(_loopEdge, new Rect(Math.Max(loop.Left, loop.Right - 1), 0, 1, h));
            }

            if (CuePointSec is double cueSec)
            {
                double cx = _geometry.XOfSeconds(cueSec, _trackSecs, w);
                context.FillRectangle(_cuePoint, new Rect(cx - 0.5, 0, 1.5, h));
                using (context.PushTransform(Matrix.CreateTranslation(cx, 0)))
                    context.DrawGeometry(_cuePoint, null, _markerShape);
            }

            if (_cueBrushes.Length > 0)
            {
                if (_gesture.WithPreview(MemoryPoints) is { Length: > 0 } points)
                {
                    foreach (var point in points)
                    {
                        if (point.EndSec is double end)
                        {
                            if (_geometry.Region(point.StartSec, end, _trackSecs, w) is { } bar)
                                context.FillRectangle(CueBrush(point.Colour, dim: !point.IsActiveLoop),
                                    new Rect(bar.Left, h - SavedLoopBarHeight, Math.Max(1, bar.Width), SavedLoopBarHeight));
                            continue;
                        }
                        double mx = _geometry.XOfSeconds(point.StartSec, _trackSecs, w);
                        using (context.PushTransform(Matrix.CreateTranslation(mx, 0)))
                            context.DrawGeometry(CueBrush(point.Colour, dim: false), null, _markerShape);
                    }
                }

                if (HotCues is { Length: > 0 } cues)
                    DrawHotCues(context, cues, w, h);
            }
        }

        DrawTransition(context, w, h);

        // Snap to whole device pixels (the bake is drawn 1:1 in device pixels, so a DIP-rounded line blurs
        // at fractional render scales): a 4 px backdrop halo under a 2 px playhead, 1 px outline each side.
        double devLeft = Math.Round(px * _wantedScale) - 1;
        context.FillRectangle(_playheadHalo, new Rect((devLeft - 1) / _wantedScale, 0, 4 / _wantedScale, h));
        context.FillRectangle(_playhead, new Rect(devLeft / _wantedScale, 0, 2 / _wantedScale, h));
    }

    /// <summary>A memory cue's triangle or a saved loop's bar was clicked: call it.</summary>
    public event Action<int>? MemoryPointClicked
    {
        add => _gesture.Clicked += value;
        remove => _gesture.Clicked -= value;
    }

    /// <summary>A memory cue's triangle or a saved loop's bar was dragged and let go: the point's id, its new start and
    /// end (null for a memory cue) in track seconds, and whether to snap (false while Alt is held).</summary>
    public event Action<int, double, double?, bool>? MemoryPointDragged
    {
        add => _gesture.Dragged += value;
        remove => _gesture.Dragged -= value;
    }

    /// <summary>A memory cue's triangle or a saved loop's bar was right-clicked: open its menu.</summary>
    public event Action<int>? MemoryPointContextRequested
    {
        add => _gesture.ContextRequested += value;
        remove => _gesture.ContextRequested -= value;
    }

    private double SecondsAt(double x) => Bounds.Width <= 0 ? 0 : Math.Clamp(x / Bounds.Width, 0, 1) * _trackSecs;

    private MemoryHit HitAt(Point pos) =>
        _hitTester.Minimap(_gesture.WithPreview(MemoryPoints), _trackSecs, Bounds.Width, Bounds.Height, pos.X, pos.Y);

    protected override void OnPointerPressed(Avalonia.Input.PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var current = e.GetCurrentPoint(this);
        bool right = current.Properties.IsRightButtonPressed;
        if (!right && !current.Properties.IsLeftButtonPressed) return;
        // Shift-click belongs to the phrase transitions.
        if ((e.KeyModifiers & Avalonia.Input.KeyModifiers.Shift) != 0) return;
        var pos = current.Position;
        if (!_gesture.Press(HitAt(pos), MemoryPoints, pos.X, SecondsAt(pos.X), right)) return;
        e.Handled = true;
        if (_gesture.IsActive) e.Pointer.Capture(this);
    }

    protected override void OnPointerMoved(Avalonia.Input.PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var pos = e.GetPosition(this);
        if (_gesture.IsActive)
        {
            _gesture.Move(pos.X, SecondsAt(pos.X));
            if (_gesture.Preview is not null) InvalidateVisual();
            e.Handled = true;
            return;
        }
        Cursor = HitAt(pos).IsHit ? _handCursor ??= new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand) : null;
    }

    protected override void OnPointerReleased(Avalonia.Input.PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_gesture.IsActive) return;
        var pos = e.GetPosition(this);
        _gesture.Release(pos.X, SecondsAt(pos.X), snap: (e.KeyModifiers & Avalonia.Input.KeyModifiers.Alt) == 0);
        e.Pointer.Capture(null);
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnPointerCaptureLost(Avalonia.Input.PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (!_gesture.IsActive) return;
        _gesture.Cancel();
        InvalidateVisual();
    }

    /// <summary>The coming mix: a bracket from the phrase line to the window's end (a tint, both edges, and a bar along
    /// the top and the bottom), or a single 2-DIP line when the window has no length.</summary>
    private void DrawTransition(DrawingContext context, double w, double h)
    {
        if (TransitionLineSec is not double lineSec || _trackSecs <= 0) return;
        const double Edge = 2;
        if (TransitionEndSec is double endSec && _geometry.Region(lineSec, endSec, _trackSecs, w) is { } box)
        {
            context.FillRectangle(_transitionFill, new Rect(box.Left, 0, box.Width, h));
            context.FillRectangle(_transitionEdge, new Rect(box.Left, 0, box.Width, Edge));
            context.FillRectangle(_transitionEdge, new Rect(box.Left, h - Edge, box.Width, Edge));
            context.FillRectangle(_transitionEdge, new Rect(box.Left, 0, Edge, h));
            context.FillRectangle(_transitionEdge, new Rect(Math.Max(box.Left, box.Right - Edge), 0, Edge, h));
            return;
        }
        double x = _geometry.XOfSeconds(lineSec, _trackSecs, w);
        context.FillRectangle(_transitionEdge, new Rect(x - Edge / 2, 0, Edge, h));
    }
}
