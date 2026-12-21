using Sholto.Data;
using Sholto.Interface.MainUI.Theming;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Draws a deck's memory cues, saved loops, hot cues, the pending loop-in and the running loop's drag
/// handles on the scrolling waveform (see <see cref="IWaveformMemoryPainter"/>). A memory cue is a line and a
/// flag in its colour with its name beside the flag; a saved loop a bracket bar along the top (outlined and dim
/// when inactive, filled with a star when active); a hot cue a line and a numbered tab on the bottom edge; the
/// pending loop-in a dashed line with an arrow tab, in the loop colour. Paints, paths and the layout list are
/// cached per render thread, so a steady frame allocates nothing once warm.</summary>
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
    private const int PadCount = 8;

    private readonly string[] _padLabels;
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

    private WaveformPalette? _coloursFor;
    private SKColor[] _cueColours = [];

    public WaveformMemoryPainter()
    {
        _padLabels = new string[PadCount];
        for (var i = 0; i < PadCount; i++) _padLabels[i] = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public SKColor[] CueColours(WaveformPalette palette)
    {
        if (ReferenceEquals(palette, _coloursFor)) return _cueColours;
        var colours = new SKColor[palette.Cues.Count];
        for (var i = 0; i < colours.Length; i++)
        {
            var c = palette.Cues[i];
            colours[i] = new SKColor(c.R, c.G, c.B, c.A);
        }
        _cueColours = colours;
        _coloursFor = palette;
        return colours;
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
                if (named && label is not null) label = FitTabLabel(label, c.Name!.Trim());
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

    private float TabWidth(string label)
    {
        if (label.Length <= 1) return TabW;
        var text = _text.Value!;
        text.TextSize = TabTextSize;
        return Math.Max(TabW, text.MeasureText(label) + 2 * TabPad);
    }

    /// <summary>A named tab that would run into the next hot cue's tab falls back to its number only.</summary>
    private void ResolveTabOverlap(List<MemoryMark> marks, int first)
    {
        var order = new List<int>();
        for (var i = first; i < marks.Count; i++) order.Add(i);
        order.Sort((a, b) => marks[a].X.CompareTo(marks[b].X));
        for (var k = 0; k + 1 < order.Count; k++)
        {
            var m = marks[order[k]];
            if (m.Label is not { Length: > 1 } label) continue;
            if (m.X + TabWidth(label) + NameGap > marks[order[k + 1]].X)
                marks[order[k]] = m with { Label = _padLabels[m.Id] };
        }
    }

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
        var tabW = mark.Label is { } l ? TabWidth(l) : TabW;
        canvas.DrawRect(mark.X, height - TabH, tabW, TabH, fill);
        if (mark.Label is { } label)
        {
            var text = _text.Value!;
            text.TextSize = TabTextSize;
            text.Color = layer.Background;
            var w = text.MeasureText(label);
            canvas.DrawText(label, mark.X + (tabW - w) / 2f, height - (TabH - TabTextSize) / 2f - 2f, text);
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
