using Avalonia;
using Avalonia.Media;
using Sholto.Data.Cues;
using Sholto.Interface.MainUI.Controls.MemoryMarks;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>See <see cref="IMinimapMarkerPainter"/>.</summary>
internal sealed class MinimapMarkerPainter : IMinimapMarkerPainter
{
    private const double MarkerHalfWidth = 4;
    private const double MarkerHeight = MemoryMarkMetrics.MinimapCueHeight;
    private const double SavedLoopBarHeight = MemoryMarkMetrics.MinimapLoopBarHeight;

    private readonly IMinimapGeometry _geometry;
    private readonly IMinimapCueBrushes _brushes;
    private readonly SolidColorBrush _cuePoint = new();
    private readonly StreamGeometry _markerShape = new();

    public MinimapMarkerPainter(IMinimapGeometry geometry, IMinimapCueBrushes brushes)
    {
        _geometry = geometry;
        _brushes = brushes;
        using var ctx = _markerShape.Open();
        ctx.BeginFigure(new Point(-MarkerHalfWidth, 0), true);
        ctx.LineTo(new Point(MarkerHalfWidth, 0));
        ctx.LineTo(new Point(0, MarkerHeight));
        ctx.EndFigure(true);
    }

    public void Retone(WaveformPalette palette) => _cuePoint.Color = palette.CuePoint.WithOpacity(1);

    public void DrawCuePoint(DrawingContext context, double cueSec, double trackSecs, double w, double h)
    {
        double cx = _geometry.XOfSeconds(cueSec, trackSecs, w);
        context.FillRectangle(_cuePoint, new Rect(cx - 0.5, 0, 1.5, h));
        using (context.PushTransform(Matrix.CreateTranslation(cx, 0)))
            context.DrawGeometry(_cuePoint, null, _markerShape);
    }

    public void DrawMemoryPoints(DrawingContext context, MemoryPoint[] points, double trackSecs, double w, double h)
    {
        foreach (var point in points)
        {
            if (point.EndSec is double end)
            {
                if (_geometry.Region(point.StartSec, end, trackSecs, w) is { } bar)
                    context.FillRectangle(_brushes.For(point.Colour, dim: !point.IsActiveLoop),
                        new Rect(bar.Left, h - SavedLoopBarHeight, Math.Max(1, bar.Width), SavedLoopBarHeight));
                continue;
            }
            double mx = _geometry.XOfSeconds(point.StartSec, trackSecs, w);
            using (context.PushTransform(Matrix.CreateTranslation(mx, 0)))
                context.DrawGeometry(_brushes.For(point.Colour, dim: false), null, _markerShape);
        }
    }
}
