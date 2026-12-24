using Sholto.Data.Transitions;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>Draws a phrase transition over a deck's waveform while it is Armed, in PreRoll or Running: two full-height lines in
/// the transition colour, the IN marker where the incoming deck starts and the OUT marker by when the mix should be done, with
/// a tint between them. A badge beside each line names it, and the one counted to (IN while queued, OUT while Running) also
/// shows the bars to go, or in the last bar four beat cells with the beats to go lit. The badges sit on the top edge for the
/// outgoing deck and on the bottom edge for the incoming one. Idle, Done, Cancelled and Refused draw nothing. Paints and
/// labels are cached per render thread; nothing is allocated per frame once warm.</summary>
internal sealed class WaveformTransitionPainter : IWaveformTransitionPainter
{
    private const float LineW = 3f;
    private const byte TintAlpha = 0x30;
    private const float BadgeH = 16f;
    private const float BadgePadX = 4f;
    private const float BadgeGap = 3f;
    private const float FontSize = 12f;
    private const float CellW = 5f;
    private const float CellGap = 2f;
    private const int BeatsPerBar = 4;
    private const byte DimCellAlpha = 0x60;
    private const int CachedCounts = 65;
    private const string InName = "IN";
    private const string OutName = "OUT";

    private readonly ThreadLocal<SKPaint> _fill = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _text = new(() => new SKPaint
    {
        Style = SKPaintStyle.Fill, IsAntialias = true, TextSize = FontSize, Typeface = SKTypeface.Default, FakeBoldText = true,
    });
    private readonly string[] _inCounts = Enumerable.Range(0, CachedCounts).Select(n => $"{InName} {n}").ToArray();
    private readonly string[] _outCounts = Enumerable.Range(0, CachedCounts).Select(n => $"{OutName} {n}").ToArray();

    public void Draw(SKCanvas canvas, in WaveformTransitionLayer layer, float width, float height, double centreSec, double pxPerSec)
    {
        if (layer.Window is not { } w || !Shows(w.Stage)) return;
        var fill = _fill.Value!;
        float xIn = (float)((w.LineSec - centreSec) * pxPerSec) + width / 2f;
        float xOut = (float)((w.EndSec - centreSec) * pxPerSec) + width / 2f;

        float x0 = Math.Max(0, xIn), x1 = Math.Min(width, xOut);
        if (x1 > x0)
        {
            fill.Color = layer.Colour.WithAlpha(TintAlpha);
            canvas.DrawRect(x0, 0, x1 - x0, height, fill);
        }

        bool mixing = w.Stage == TransitionStage.Running;
        DrawMarker(canvas, layer, w, xIn, InName, _inCounts, counts: !mixing && w.ShowCountdown, width, height);
        if (xOut > xIn) DrawMarker(canvas, layer, w, xOut, OutName, _outCounts, counts: mixing, width, height);
    }

    private bool Shows(TransitionStage stage) =>
        stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running;

    /// <summary>The line at <paramref name="x"/> and its badge to the left, between it and the approaching playhead.</summary>
    private void DrawMarker(SKCanvas canvas, in WaveformTransitionLayer layer, WaveformTransitionWindow w, float x,
        string name, string[] nameAndCount, bool counts, float width, float height)
    {
        var fill = _fill.Value!;
        if (x > -LineW && x < width + LineW)
        {
            fill.Color = layer.Colour;
            canvas.DrawRect(x - LineW / 2f, 0, LineW, height, fill);
        }

        bool cells = counts && w.BarsToGo <= 1;
        string label = !counts || cells ? name
            : w.BarsToGo < CachedCounts ? nameAndCount[w.BarsToGo]
            : $"{name} {w.BarsToGo}";
        var text = _text.Value!;
        float labelW = text.MeasureText(label);
        float cellsW = cells ? BadgePadX + BeatsPerBar * CellW + (BeatsPerBar - 1) * CellGap : 0;
        float badgeW = 2 * BadgePadX + labelW + cellsW;
        float left = x - LineW / 2f - BadgeGap - badgeW;
        if (left > width || left + badgeW < 0) return;
        float top = w.IsOutgoing ? 0f : height - BadgeH;

        fill.Color = layer.Colour;
        canvas.DrawRect(left, top, badgeW, BadgeH, fill);
        text.Color = layer.Ink;
        canvas.DrawText(label, left + BadgePadX, top + (BadgeH + FontSize) / 2f - 2f, text);
        if (!cells) return;

        float cellLeft = left + 2 * BadgePadX + labelW, cellTop = top + 3f, cellH = BadgeH - 6f;
        for (int i = 0; i < BeatsPerBar; i++)
        {
            // The cells empty from the left as the beats pass: BeatsToGo of them, rightmost, stay lit.
            bool lit = i >= BeatsPerBar - w.BeatsToGo;
            fill.Color = lit ? layer.Ink : layer.Ink.WithAlpha(DimCellAlpha);
            canvas.DrawRect(cellLeft + i * (CellW + CellGap), cellTop, CellW, cellH, fill);
        }
    }
}
