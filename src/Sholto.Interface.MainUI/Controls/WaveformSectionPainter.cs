using Sholto.Data;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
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
    // A neutral section is a quiet tint of the label colour, as on the minimap.
    private const byte NeutralAlpha = 0x55;

    private readonly SKPaint _fill = new() { Style = SKPaintStyle.Fill, IsAntialias = false };
    private MinimapPalette? _palette;
    private SKColor[] _colours = [];

    public SKColor[] KindColours(MinimapPalette palette)
    {
        if (ReferenceEquals(_palette, palette)) return _colours;
        var kinds = Enum.GetValues<DeckSectionKind>();
        var colours = new SKColor[kinds.Length];
        foreach (var kind in kinds)
        {
            var c = palette.For(kind).ToSk();
            colours[(int)kind] = kind == DeckSectionKind.Section ? c.WithAlpha(NeutralAlpha) : c;
        }
        _palette = palette;
        _colours = colours;
        return colours;
    }

    public void Draw(SKCanvas canvas, in WaveformSectionLayer layer, float width, double centreSec, double pxPerSec)
    {
        if (layer.Sections is not { Count: > 0 } sections || layer.BarPeriodSec <= 0 || pxPerSec <= 0) return;
        for (int i = 0; i < sections.Count; i++)
        {
            var s = sections[i];
            float x0 = (float)((layer.FirstDownbeatSec + s.StartBar * layer.BarPeriodSec - centreSec) * pxPerSec) + width / 2f;
            float x1 = (float)((layer.FirstDownbeatSec + s.EndBar * layer.BarPeriodSec - centreSec) * pxPerSec) + width / 2f;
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
