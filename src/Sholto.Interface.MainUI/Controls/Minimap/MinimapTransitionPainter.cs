using Avalonia;
using Avalonia.Media;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.Minimap;

/// <summary>See <see cref="IMinimapTransitionPainter"/>.</summary>
internal sealed class MinimapTransitionPainter(IMinimapGeometry geometry) : IMinimapTransitionPainter
{
    private const double Edge = 2;
    private const double FillOpacity = 0.25;

    private readonly IMinimapGeometry _geometry = geometry;
    private readonly SolidColorBrush _fill = new();
    private readonly SolidColorBrush _edge = new();

    public void Retone(MinimapPalette palette)
    {
        _fill.Color = palette.Transition.WithOpacity(FillOpacity);
        _edge.Color = palette.Transition.WithOpacity(1);
    }

    public void Draw(DrawingContext context, double? transitionLineSec, double? transitionEndSec, double trackSecs, double w, double h)
    {
        if (transitionLineSec is not double lineSec || trackSecs <= 0) return;
        if (transitionEndSec is double endSec && _geometry.Region(lineSec, endSec, trackSecs, w) is { } box)
        {
            context.FillRectangle(_fill, new Rect(box.Left, 0, box.Width, h));
            context.FillRectangle(_edge, new Rect(box.Left, 0, box.Width, Edge));
            context.FillRectangle(_edge, new Rect(box.Left, h - Edge, box.Width, Edge));
            context.FillRectangle(_edge, new Rect(box.Left, 0, Edge, h));
            context.FillRectangle(_edge, new Rect(Math.Max(box.Left, box.Right - Edge), 0, Edge, h));
            return;
        }
        double x = _geometry.XOfSeconds(lineSec, trackSecs, w);
        context.FillRectangle(_edge, new Rect(x - Edge / 2, 0, Edge, h));
    }
}
