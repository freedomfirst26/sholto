using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>Draws a deck's memory cues, saved loops, hot cues, the pending loop-in and the running loop's drag
/// handles on the scrolling waveform (see <see cref="IWaveformMemoryPainter"/>). A memory cue is a line and a
/// flag in its colour with its name beside the flag; a saved loop a bracket bar along the top (outlined and dim
/// when inactive, filled with a star when active); a hot cue a line and a numbered tab on the bottom edge; the
/// pending loop-in a dashed line with an arrow tab, in the loop colour. Paints, paths and the layout list are
/// cached per render thread, and each pad's fitted label with its width until the cue is renamed, so a steady frame
/// allocates nothing once warm.</summary>
internal sealed class WaveformMemoryPainter : IWaveformMemoryPainter
{
    private const float BracketTop = MemoryMarkMetrics.BracketTop;
    private const float BracketH = MemoryMarkMetrics.BracketHeight;
    private const float FlagTop = MemoryMarkMetrics.FlagTop;
    private const float FlagW = MemoryMarkMetrics.FlagWidth;
    private const float FlagH = MemoryMarkMetrics.FlagHeight;
    private const float FlagNotch = 4f;
    private const float NameGap = 3f;
    private const float NameSize = 11f;
    private const float NameRoom = 200f;      // a cue left of the screen may still show its name
    private const float TabW = 18f;
    private const float TabH = 18f;
    private const float TabPad = 3f;
    private const float TabTextSize = 13f;
    private const float PendingTabW = 16f;
    private const float PendingTabH = 12f;
    private const float HandleW = MemoryMarkMetrics.HandleWidth;
    private const float HandleH = MemoryMarkMetrics.HandleHeight;
    private const float LineW = 2f;
    private const float LineEdgeW = 4f;
    private const float StarOuter = 5f;
    private const float StarInner = 2.2f;
    private const byte DimAlpha = 0x80;
    private const int PadCount = MemoryMarkMetrics.HotCuePadCount;

    private readonly string[] _padLabels;
    // Each pad's last named label, fitted and measured. An entry never changes and is swapped whole, so the UI and render
    // threads can share it.
    private readonly HotCueTabLabel?[] _namedLabels = new HotCueTabLabel?[PadCount];
    private readonly ThreadLocal<List<MemoryMark>> _marks = new(() => new List<MemoryMark>(32));
    private readonly ThreadLocal<SKPaint> _fill = new(() => new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true });
    private readonly ThreadLocal<SKPaint> _stroke = new(() => new SKPaint { Style = SKPaintStyle.Stroke, IsAntialias = false });
    private readonly ThreadLocal<SKPaint> _text = new(() => new SKPaint
    {
        IsAntialias = true, Typeface = SKTypeface.FromFamilyName(null, SKFontStyle.Bold),
    });
    private readonly ThreadLocal<SKPathEffect> _dash = new(() => SKPathEffect.CreateDash([4f, 3f], 0));
    private readonly ThreadLocal<SKPath> _flag = new(() => new SKPath());
    private readonly ThreadLocal<SKPath> _star = new(() => new SKPath());
    private readonly ThreadLocal<SKPath> _arrow = new(() => new SKPath());

    public WaveformMemoryPainter()
    {
        _padLabels = new string[PadCount];
        for (var i = 0; i < PadCount; i++) _padLabels[i] = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public IReadOnlyList<MemoryMark> Layout(in WaveformMemoryLayer layer, float width, double centreSec, double pxPerSec)
    {
        var marks = _marks.Value!;
        marks.Clear();
        if (layer.Points is { Length: > 0 } points)
        {
            foreach (var p in points)
            {
                if (p.EndSec is not double end) continue;
                float x0 = X(p.StartSec, width, centreSec, pxPerSec), x1 = X(end, width, centreSec, pxPerSec);
                if (x1 < 0 || x0 > width) continue;
                marks.Add(new MemoryMark(MemoryMarkKind.SavedLoop, p.Id, x0, x1, p.Colour, p.Name, p.IsActiveLoop, p.Id == layer.RunningSavedLoopId));
            }
            foreach (var p in points)
            {
                if (p.IsLoop) continue;
                var x = X(p.StartSec, width, centreSec, pxPerSec);
                if (x < -(p.Name is null ? FlagW : NameRoom) || x > width + LineEdgeW) continue;
                marks.Add(new MemoryMark(MemoryMarkKind.MemoryCue, p.Id, x, x, p.Colour, p.Name, false, false));
            }
        }
        if (layer.HotCues is { Length: > 0 } cues)
        {
            var firstHot = marks.Count;
            foreach (var c in cues)
            {
                var x = X(c.PositionSec, width, centreSec, pxPerSec);
                var named = !string.IsNullOrWhiteSpace(c.Name);
                if (x < -(named ? MemoryMarkMetrics.HotCueTabMaxWidth : TabW) || x > width + LineEdgeW) continue;
                var label = c.Pad is >= 0 and < PadCount ? _padLabels[c.Pad] : null;
                if (named && label is not null) label = NamedLabel(c.Pad, c.Name!).Label;
                marks.Add(new MemoryMark(MemoryMarkKind.HotCue, c.Pad, x, x, c.Colour, label, false, false));
            }
            ResolveTabOverlap(marks, firstHot);
        }
        if (layer.PendingInSec is double pending)
        {
            var x = X(pending, width, centreSec, pxPerSec);
            if (x >= -PendingTabW && x <= width + PendingTabW)
                marks.Add(new MemoryMark(MemoryMarkKind.PendingLoopIn, 0, x, x, default, null, false, false));
        }
        return marks;
    }

    /// <summary>The pad's label for this cue name: fitted once, then reused until the name changes.</summary>
    private HotCueTabLabel NamedLabel(int pad, string name)
    {
        if (_namedLabels[pad] is { } known && known.Name == name) return known;
        var label = FitTabLabel(_padLabels[pad], name.Trim());
        return _namedLabels[pad] = new HotCueTabLabel(name, label, MeasureTabText(label));
    }

    private float MeasureTabText(string label)
    {
        var text = _text.Value!;
        text.TextSize = TabTextSize;
        return text.MeasureText(label);
    }

    /// <summary>The width of a hot-cue mark's text: the pad's kept one when that is the label it shows.</summary>
    private float LabelWidth(int pad, string label) =>
        _namedLabels[pad] is { } known && ReferenceEquals(known.Label, label) ? known.TextWidth : MeasureTabText(label);

    /// <summary>"number name", the name ellipsised so the tab stays within <see cref="MemoryMarkMetrics.HotCueTabMaxWidth"/>.</summary>
    private string FitTabLabel(string number, string name)
    {
        var text = _text.Value!;
        text.TextSize = TabTextSize;
        var max = MemoryMarkMetrics.HotCueTabMaxWidth - 2 * TabPad;
        var full = number + " " + name;
        if (text.MeasureText(full) <= max) return full;
        for (var n = name.Length - 1; n > 0; n--)
        {
            var cut = number + " " + name[..n].TrimEnd() + "…";
            if (text.MeasureText(cut) <= max) return cut;
        }
        return number;
    }

    private float TabWidth(string label, float textWidth) => label.Length <= 1 ? TabW : Math.Max(TabW, textWidth + 2 * TabPad);

    /// <summary>A named tab that would run into the next hot cue's tab falls back to its number only.</summary>
    private void ResolveTabOverlap(List<MemoryMark> marks, int first)
    {
        for (var i = first; i < marks.Count; i++)
        {
            var m = marks[i];
            if (m.Label is not { Length: > 1 } label) continue;
            if (m.X + TabWidth(label, LabelWidth(m.Id, label)) + NameGap > NextTabX(marks, first, i))
                marks[i] = m with { Label = _padLabels[m.Id] };
        }
    }

    /// <summary>Where the next hot cue to the right of mark <paramref name="index"/> sits (of two on the same spot, the later
    /// in the list counts as next), or infinity when it is the last. At most eight cues, so no sorted copy is needed.</summary>
    private float NextTabX(List<MemoryMark> marks, int first, int index)
    {
        var x = marks[index].X;
        var next = float.PositiveInfinity;
        for (var i = first; i < marks.Count; i++)
        {
            var other = marks[i].X;
            if ((other > x || (other == x && i > index)) && other < next) next = other;
        }
        return next;
    }

    /// <summary>The colour a mark is drawn in: its cue colour, dimmed for a saved loop that is neither active
    /// nor running.</summary>
    public SKColor ColourOf(in MemoryMark mark, SKColor[] cues)
    {
        if (cues.Length == 0) return SKColors.Transparent;
        var colour = cues[Math.Clamp((int)mark.Colour, 0, cues.Length - 1)];
        return mark.Kind == MemoryMarkKind.SavedLoop && !mark.IsActive && !mark.IsRunning ? colour.WithAlpha(DimAlpha) : colour;
    }

    public void Draw(SKCanvas canvas, in WaveformMemoryLayer layer, float width, float height, double centreSec, double pxPerSec)
    {
        var marks = Layout(layer, width, centreSec, pxPerSec);
        for (var i = 0; i < marks.Count; i++)
        {
            var mark = marks[i];
            switch (mark.Kind)
            {
                case MemoryMarkKind.SavedLoop: DrawSavedLoop(canvas, mark, layer, width); break;
                case MemoryMarkKind.MemoryCue: DrawMemoryCue(canvas, mark, layer, height); break;
                case MemoryMarkKind.HotCue: DrawHotCue(canvas, mark, layer, height); break;
                case MemoryMarkKind.PendingLoopIn: DrawPendingIn(canvas, mark.X, layer, height); break;
            }
        }
        if (layer.LoopStartSec is double ls && layer.LoopEndSec is double le && le > ls)
        {
            DrawHandle(canvas, X(ls, width, centreSec, pxPerSec), layer, width, height);
            DrawHandle(canvas, X(le, width, centreSec, pxPerSec), layer, width, height);
        }
    }

    private float X(double sec, float width, double centreSec, double pxPerSec) => (float)((sec - centreSec) * pxPerSec) + width / 2f;

    private void DrawSavedLoop(SKCanvas canvas, in MemoryMark mark, in WaveformMemoryLayer layer, float width)
    {
        var colour = ColourOf(mark, layer.Cues);
        float x0 = Math.Max(-2f, mark.X), x1 = Math.Min(width + 2f, mark.EndX);
        if (mark.IsActive)
        {
            var fill = _fill.Value!;
            fill.Color = colour;
            canvas.DrawRect(x0, BracketTop, x1 - x0, BracketH, fill);
            if (mark.X >= 0 && mark.EndX - mark.X > StarOuter * 3)
            {
                fill.Color = layer.Background;
                canvas.Save();
                canvas.Translate(mark.X + StarOuter + 3f, BracketTop + BracketH / 2f);
                canvas.DrawPath(Star(), fill);
                canvas.Restore();
            }
        }
        else
        {
            var stroke = _stroke.Value!;
            stroke.PathEffect = null;
            stroke.StrokeWidth = 1.5f;
            stroke.Color = colour;
            canvas.DrawRect(x0 + 0.75f, BracketTop + 0.75f, Math.Max(0, x1 - x0 - 1.5f), BracketH - 1.5f, stroke);
        }
    }

    private void DrawMemoryCue(SKCanvas canvas, in MemoryMark mark, in WaveformMemoryLayer layer, float height)
    {
        var colour = ColourOf(mark, layer.Cues);
        DrawLine(canvas, mark.X, FlagTop, height, colour, layer.Edge);

        var flag = _flag.Value!;
        flag.Reset();
        flag.MoveTo(mark.X, FlagTop);
        flag.LineTo(mark.X + FlagW, FlagTop);
        flag.LineTo(mark.X + FlagW - FlagNotch, FlagTop + FlagH / 2f);
        flag.LineTo(mark.X + FlagW, FlagTop + FlagH);
        flag.LineTo(mark.X, FlagTop + FlagH);
        flag.Close();
        var fill = _fill.Value!;
        fill.Color = colour;
        canvas.DrawPath(flag, fill);

        if (mark.Label is { Length: > 0 } name)
        {
            var text = _text.Value!;
            text.TextSize = NameSize;
            text.Color = colour;
            canvas.DrawText(name, mark.X + FlagW + NameGap, FlagTop + FlagH - 2f, text);
        }
    }

    private void DrawHotCue(SKCanvas canvas, in MemoryMark mark, in WaveformMemoryLayer layer, float height)
    {
        var colour = ColourOf(mark, layer.Cues);
        DrawLine(canvas, mark.X, 0, height, colour, layer.Edge);
        var fill = _fill.Value!;
        fill.Color = colour;
        var textW = mark.Label is { } l ? LabelWidth(mark.Id, l) : 0f;
        var tabW = mark.Label is { } t ? TabWidth(t, textW) : TabW;
        canvas.DrawRect(mark.X, height - TabH, tabW, TabH, fill);
        if (mark.Label is { } label)
        {
            var text = _text.Value!;
            text.TextSize = TabTextSize;
            text.Color = layer.Background;
            canvas.DrawText(label, mark.X + (tabW - textW) / 2f, height - (TabH - TabTextSize) / 2f - 2f, text);
        }
    }

    private void DrawPendingIn(SKCanvas canvas, float x, in WaveformMemoryLayer layer, float height)
    {
        var colour = layer.Loop.WithAlpha(0xFF);
        var stroke = _stroke.Value!;
        stroke.StrokeWidth = LineW;
        stroke.Color = colour;
        stroke.PathEffect = _dash.Value;
        canvas.DrawLine(x, 0, x, height - PendingTabH, stroke);
        stroke.PathEffect = null;

        var fill = _fill.Value!;
        fill.Color = colour;
        var tab = new SKRect(x - PendingTabW / 2f, height - PendingTabH, x + PendingTabW / 2f, height);
        canvas.DrawRoundRect(tab, 2f, 2f, fill);

        var arrow = _arrow.Value!;
        arrow.Reset();
        float cy = height - PendingTabH / 2f;
        arrow.MoveTo(x - 5f, cy - 1f);
        arrow.LineTo(x + 1f, cy - 1f);
        arrow.LineTo(x + 1f, cy - 4f);
        arrow.LineTo(x + 6f, cy);
        arrow.LineTo(x + 1f, cy + 4f);
        arrow.LineTo(x + 1f, cy + 1f);
        arrow.LineTo(x - 5f, cy + 1f);
        arrow.Close();
        fill.Color = layer.Background;
        canvas.DrawPath(arrow, fill);
    }

    private void DrawHandle(SKCanvas canvas, float x, in WaveformMemoryLayer layer, float width, float height)
    {
        if (x < -HandleW || x > width + HandleW) return;
        var rect = new SKRect(x - HandleW / 2f, (height - HandleH) / 2f, x + HandleW / 2f, (height + HandleH) / 2f);
        var fill = _fill.Value!;
        fill.Color = layer.Loop.WithAlpha(0xFF);
        canvas.DrawRoundRect(rect, 2f, 2f, fill);
        var stroke = _stroke.Value!;
        stroke.PathEffect = null;
        stroke.StrokeWidth = 1f;
        stroke.Color = layer.Background;
        canvas.DrawRoundRect(rect, 2f, 2f, stroke);
    }

    private void DrawLine(SKCanvas canvas, float x, float top, float height, SKColor colour, SKColor edge)
    {
        var stroke = _stroke.Value!;
        stroke.PathEffect = null;
        stroke.StrokeWidth = LineEdgeW;
        stroke.Color = edge;
        canvas.DrawLine(x, top, x, height, stroke);
        stroke.StrokeWidth = LineW;
        stroke.Color = colour;
        canvas.DrawLine(x, top, x, height, stroke);
    }

    /// <summary>A five-pointed star centred on the origin, built once per render thread.</summary>
    private SKPath Star()
    {
        var star = _star.Value!;
        if (!star.IsEmpty) return star;
        for (var i = 0; i < 10; i++)
        {
            var r = i % 2 == 0 ? StarOuter : StarInner;
            var a = -Math.PI / 2 + i * Math.PI / 5;
            var p = new SKPoint((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a)));
            if (i == 0) star.MoveTo(p); else star.LineTo(p);
        }
        star.Close();
        return star;
    }
}
