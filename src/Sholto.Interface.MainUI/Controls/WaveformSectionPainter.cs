using Sholto.Music;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>See <see cref="IWaveformSectionPainter"/>. Allocates nothing per frame once warm.</summary>
internal sealed class WaveformSectionPainter : IWaveformSectionPainter
{
    /// <summary>Height of the band along the top edge. It sits under the beat ticks (0-5 px), which paint over it, and
    /// above the saved-loop brackets (from 6 px), so no cue tab, flag or label is covered.</summary>
    public const float BandHeight = 6f;
    /// <summary>Width of the gap in the background colour that separates two sections.</summary>
    public const float GapWidth = 1f;

    private readonly SKPaint _fill = new() { Style = SKPaintStyle.Fill, IsAntialias = false };

    public void Draw(SKCanvas canvas, in WaveformSectionLayer layer, float width, double centreSec, double pxPerSec)
    {
        if (layer.Sections is not { Count: > 0 } sections || layer.BarPeriodSec <= 0 || pxPerSec <= 0) return;
        var bars = new BarGrid(layer.FirstDownbeatSec, layer.BarPeriodSec);
        for (int i = 0; i < sections.Count; i++)
        {
            var s = sections[i];
            float x0 = (float)((bars.SecondsAt(s.StartBar) - centreSec) * pxPerSec) + width / 2f;
            float x1 = (float)((bars.SecondsAt(s.EndBar) - centreSec) * pxPerSec) + width / 2f;
            if (x1 <= 0 || x0 >= width) continue;
            float cx0 = Math.Max(0, x0), cx1 = Math.Min(width, x1);
            int kind = (int)s.Kind;
            _fill.Color = kind < layer.Colours.Length ? layer.Colours[kind] : layer.Gap;
            canvas.DrawRect(cx0, 0, cx1 - cx0, BandHeight, _fill);
            if (x0 > 0 && i > 0)
            {
                _fill.Color = layer.Gap;
                canvas.DrawRect(x0, 0, GapWidth, BandHeight, _fill);
            }
        }
    }
}
