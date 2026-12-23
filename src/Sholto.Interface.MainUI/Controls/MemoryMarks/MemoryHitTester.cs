using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Interface.MainUI.Controls.Minimap;

namespace Sholto.Interface.MainUI.Controls.MemoryMarks;

/// <summary>Finds the memory mark under the mouse (see <see cref="IMemoryHitTester"/>). The waveform uses the
/// painter's layout and <see cref="MemoryMarkMetrics"/>; the minimap the strip's own time→x mapping.</summary>
internal sealed class MemoryHitTester(IMinimapGeometry geometry) : IMemoryHitTester
{
    private const float R = MemoryMarkMetrics.HitRadius;

    private readonly IMinimapGeometry _geometry = geometry;

    public MemoryHit Waveform(IReadOnlyList<MemoryMark> marks, double? loopStartX, double? loopEndX, double x, double y, double height)
    {
        // 1. The running loop's handles, centred vertically: the nearer edge within the radius.
        double handleTop = (height - MemoryMarkMetrics.HandleHeight) / 2 - R;
        double handleBottom = (height + MemoryMarkMetrics.HandleHeight) / 2 + R;
        if (y >= handleTop && y <= handleBottom)
        {
            double dIn = loopStartX is double sx ? Math.Abs(x - sx) : double.MaxValue;
            double dOut = loopEndX is double ex ? Math.Abs(x - ex) : double.MaxValue;
            if (Math.Min(dIn, dOut) <= R)
                return new MemoryHit(MemoryHitKind.LoopHandle, 0, dIn <= dOut ? LoopEdge.In : LoopEdge.Out);
        }

        // 2. A saved loop's ends in the bracket band (the last drawn wins: it is on top).
        bool inBracket = y >= MemoryMarkMetrics.BracketTop - R && y <= MemoryMarkMetrics.BracketTop + MemoryMarkMetrics.BracketHeight + R;
        MemoryHit body = default;
        if (inBracket)
        {
            MemoryHit end = default;
            double best = double.MaxValue;
            for (var i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Kind != MemoryMarkKind.SavedLoop) continue;
                double dStart = Math.Abs(x - m.X), dEnd = Math.Abs(x - m.EndX);
                if (dStart <= R && dStart <= best) { best = dStart; end = new MemoryHit(MemoryHitKind.SavedLoopStart, m.Id, LoopEdge.None); }
                if (dEnd <= R && dEnd < best) { best = dEnd; end = new MemoryHit(MemoryHitKind.SavedLoopEnd, m.Id, LoopEdge.None); }
                if (x > m.X && x < m.EndX) body = new MemoryHit(MemoryHitKind.SavedLoop, m.Id, LoopEdge.None);
            }
            if (end.IsHit) return end;
        }

        // 3. A memory cue: its flag (beside the line, at the top) or its line below.
        if (y >= MemoryMarkMetrics.FlagTop - R)
        {
            bool atFlag = y <= MemoryMarkMetrics.FlagTop + MemoryMarkMetrics.FlagHeight + R;
            MemoryHit cue = default;
            double best = double.MaxValue;
            for (var i = 0; i < marks.Count; i++)
            {
                var m = marks[i];
                if (m.Kind != MemoryMarkKind.MemoryCue) continue;
                double right = atFlag ? m.X + MemoryMarkMetrics.FlagWidth : m.X;
                double d = x < m.X ? m.X - x : x > right ? x - right : 0;
                if (d <= R && d <= best) { best = d; cue = new MemoryHit(MemoryHitKind.MemoryCue, m.Id, LoopEdge.None); }
            }
            if (cue.IsHit) return cue;
        }

        // 4. The middle of a saved loop's bracket.
        return body;
    }

    public MemoryHit Minimap(MemoryPoint[]? points, double trackSeconds, double width, double height, double x, double y)
    {
        if (points is not { Length: > 0 } || trackSeconds <= 0 || width <= 0) return default;
        bool top = y <= MemoryMarkMetrics.MinimapCueHeight + R;
        bool bottom = y >= height - MemoryMarkMetrics.MinimapLoopBarHeight - R;
        MemoryHit hit = default;
        double best = double.MaxValue;
        foreach (var p in points)
        {
            if (p.EndSec is double end)
            {
                if (!bottom || _geometry.Region(p.StartSec, end, trackSeconds, width) is not { } bar) continue;
                double d = x < bar.Left ? bar.Left - x : x > bar.Right ? x - bar.Right : 0;
                if (d <= R && d <= best) { best = d; hit = new MemoryHit(MemoryHitKind.SavedLoop, p.Id, LoopEdge.None); }
                continue;
            }
            if (!top) continue;
            double dc = Math.Abs(x - _geometry.XOfSeconds(p.StartSec, trackSeconds, width));
            if (dc <= R && dc <= best) { best = dc; hit = new MemoryHit(MemoryHitKind.MemoryCue, p.Id, LoopEdge.None); }
        }
        return hit;
    }
}
