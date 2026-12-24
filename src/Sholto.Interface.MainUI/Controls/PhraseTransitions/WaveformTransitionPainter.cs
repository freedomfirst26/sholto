using Sholto.Data.Transitions;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>Draws a phrase transition over a deck's waveform: a full-height line at the phrase line in the transition
/// colour, a tint from the line to the window's end when the window has length, while a blend is Running both decks' levels
/// in their own colours (the outgoing one stepping down, the incoming one up, one step per bar), and, while the transition is Armed or
/// in PreRoll, a countdown badge beside the line: the bars to go, or in the last bar four beat cells with the beats to go
/// lit. The badge sits on the top edge for the outgoing deck and on the bottom edge for the incoming one. Idle, Done,
/// Cancelled and Refused draw nothing. Paints are cached per render thread; nothing is allocated per frame once warm.</summary>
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
    private const float LevelW = 2.5f;
    private const float LevelHalo = 1.5f;
    private const byte LevelHaloAlpha = 0xB0;
    private const float LevelMargin = 6f;

    private readonly ThreadLocal<SKPaint> _fill = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _text = new(() => new SKPaint
    {
        Style = SKPaintStyle.Fill, IsAntialias = true, TextSize = FontSize, Typeface = SKTypeface.Default, FakeBoldText = true,
    });
    private readonly string[] _counts = Enumerable.Range(0, CachedCounts).Select(n => n.ToString()).ToArray();

    public void Draw(SKCanvas canvas, in WaveformTransitionLayer layer, float width, float height, double centreSec, double pxPerSec)
    {
        if (layer.Window is not { } w || !Shows(w.Stage)) return;
        var fill = _fill.Value!;
        float xLine = (float)((w.LineSec - centreSec) * pxPerSec) + width / 2f;

        if (w.EndSec > w.LineSec)
        {
            float xEnd = (float)((w.EndSec - centreSec) * pxPerSec) + width / 2f;
            float x0 = Math.Max(0, xLine), x1 = Math.Min(width, xEnd);
            if (x1 > x0)
            {
                fill.Color = layer.Colour.WithAlpha(TintAlpha);
                canvas.DrawRect(x0, 0, x1 - x0, height, fill);
            }
        }

        if (w is { Stage: TransitionStage.Running, Shape: TransitionShape.Blend, LengthBars: > 0 })
        {
            var (outColour, inColour) = w.OutgoingDeck == 0 ? (layer.Deck1, layer.Deck2) : (layer.Deck2, layer.Deck1);
            DrawLevel(canvas, w, rising: false, outColour, layer.Ink, xLine, width, height, pxPerSec);
            DrawLevel(canvas, w, rising: true, inColour, layer.Ink, xLine, width, height, pxPerSec);
        }

        if (xLine > -LineW && xLine < width + LineW)
        {
            fill.Color = layer.Colour;
            canvas.DrawRect(xLine - LineW / 2f, 0, LineW, height, fill);
        }

        if (w.Stage is TransitionStage.Armed or TransitionStage.PreRoll)
            DrawCountdown(canvas, layer, w, xLine, width, height);
    }

    /// <summary>One deck's level through the blend, on a dark halo so it reads over the waveform. During bar k of L the
    /// crossfade position is (k + 1) / (L + 1), the rule the App mixes by, so neither line reaches the edge inside the window.</summary>
    private void DrawLevel(SKCanvas canvas, WaveformTransitionWindow w, bool rising, SKColor colour, SKColor ink,
        float xLine, float width, float height, double pxPerSec)
    {
        var fill = _fill.Value!;
        float barPx = (float)((w.EndSec - w.LineSec) / w.LengthBars * pxPerSec);
        float range = height - 2 * LevelMargin;
        for (int pass = 0; pass < 2; pass++)
        {
            float half = LevelW / 2f + (pass == 0 ? LevelHalo : 0);
            fill.Color = pass == 0 ? ink.WithAlpha(LevelHaloAlpha) : colour;
            float yBefore = 0;
            for (int k = 0; k < w.LengthBars; k++)
            {
                float position = (k + 1f) / (w.LengthBars + 1);
                float y = LevelMargin + range * (rising ? 1 - position : position);
                float x0 = xLine + k * barPx, x1 = x0 + barPx;
                if (x1 > -half && x0 < width + half)
                {
                    canvas.DrawRect(x0 - half, y - half, x1 - x0 + 2 * half, 2 * half, fill);
                    if (k > 0) canvas.DrawRect(x0 - half, Math.Min(y, yBefore), 2 * half, Math.Abs(y - yBefore), fill);
                }
                yBefore = y;
            }
        }
    }

    private bool Shows(TransitionStage stage) =>
        stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running;

    /// <summary>The badge to the left of the line, between it and the approaching playhead.</summary>
    private void DrawCountdown(SKCanvas canvas, in WaveformTransitionLayer layer, WaveformTransitionWindow w, float xLine, float width, float height)
    {
        bool lastBar = w.BarsToGo <= 1;
        float badgeW;
        string? label = null;
        var text = _text.Value!;
        if (lastBar) badgeW = 2 * BadgePadX + BeatsPerBar * CellW + (BeatsPerBar - 1) * CellGap;
        else
        {
            label = w.BarsToGo < CachedCounts ? _counts[Math.Max(0, w.BarsToGo)] : w.BarsToGo.ToString();
            badgeW = 2 * BadgePadX + text.MeasureText(label);
        }

        float right = xLine - LineW / 2f - BadgeGap;
        float left = right - badgeW;
        if (right < 0 || left > width) return;
        float top = w.IsOutgoing ? 0 : height - BadgeH;

        var fill = _fill.Value!;
        fill.Color = layer.Colour;
        canvas.DrawRect(left, top, badgeW, BadgeH, fill);

        if (label is not null)
        {
            text.Color = layer.Ink;
            float baseline = top + (BadgeH + FontSize) / 2f - 2f;
            canvas.DrawText(label, left + BadgePadX, baseline, text);
            return;
        }

        float cellTop = top + 3f, cellH = BadgeH - 6f;
        for (int i = 0; i < BeatsPerBar; i++)
        {
            // The cells empty from the left as the beats pass: BeatsToGo of them, rightmost, stay lit.
            bool lit = i >= BeatsPerBar - w.BeatsToGo;
            fill.Color = lit ? layer.Ink : layer.Ink.WithAlpha(DimCellAlpha);
            canvas.DrawRect(left + BadgePadX + i * (CellW + CellGap), cellTop, CellW, cellH, fill);
        }
    }
}
