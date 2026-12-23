using Sholto.TestSupport.Allocation;
using System.Diagnostics;
using Sholto.Interface.MainUI.Controls;

namespace Sholto.Interface.MainUI.Tests.Controls;

/// <summary>
/// The windowed beat-grid layout draws exactly what the blit drew before (every downbeat line and beat tick at the
/// same float x, in the same order), checked against the old full walk copied verbatim below, over many random
/// grids, zooms, widths and play positions; and it is much faster per frame.
/// </summary>
public sealed class WaveformBeatGridLayoutTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;

    /// <summary>The overlay maths from WaveformBlitOperation before the windowed walk, verbatim apart from
    /// collecting x instead of drawing.</summary>
    private static (List<float> Downbeats, List<float> Ticks) OldFullWalk(double[]? beats, double[]? downbeats, double spp, float refCenterPeak, double peaksPerPixel, int dstW)
    {
        var dbs = new List<float>();
        var ticks = new List<float>();
        if (downbeats is { Length: > 0 })
        {
            foreach (var t in downbeats)
            {
                float beatCol = (float)(t / spp);
                float x = (float)((beatCol - refCenterPeak) / peaksPerPixel) + dstW / 2f;
                if (x >= -2 && x < dstW + 2) dbs.Add(x);
            }
        }
        if (beats is { Length: > 0 })
        {
            const double dedupeTol = 0.001;
            for (int i = 0; i < beats.Length; i++)
            {
                double bt = beats[i];
                bool isDownbeat = false;
                if (downbeats is { Length: > 0 })
                {
                    foreach (var dt in downbeats)
                    {
                        if (Math.Abs(dt - bt) < dedupeTol) { isDownbeat = true; break; }
                    }
                }
                else if ((i % 4) == 0) isDownbeat = true;
                if (isDownbeat) continue;
                float beatCol = (float)(bt / spp);
                float x = (float)((beatCol - refCenterPeak) / peaksPerPixel) + dstW / 2f;
                if (x >= -2 && x < dstW + 2) ticks.Add(x);
            }
        }
        return (dbs, ticks);
    }

    /// <summary>A tracker-like grid: jittered beats at <paramref name="bpm"/>, every 4th a downbeat (some nudged within
    /// the 1 ms dedupe, some just outside it, some missing).</summary>
    private static (double[] Beats, double[] Downbeats) Grid(Random rng, double bpm, double seconds, double start)
    {
        var beats = new List<double>();
        var downbeats = new List<double>();
        double period = 60.0 / bpm;
        int i = 0;
        for (double t = start; t < seconds; t += period, i++)
        {
            double bt = t + (rng.NextDouble() - 0.5) * 0.004;
            beats.Add(bt);
            if (i % 4 != 0) continue;
            double r = rng.NextDouble();
            if (r < 0.70) downbeats.Add(bt);
            else if (r < 0.85) downbeats.Add(bt + (rng.NextDouble() - 0.5) * 0.0018);  // inside the 1 ms tolerance
            else if (r < 0.95) downbeats.Add(bt + 0.0011 + rng.NextDouble() * 0.01);    // just outside it
        }
        beats.Sort();
        downbeats.Sort();
        return (beats.ToArray(), downbeats.ToArray());
    }

    private static void AssertSame((List<float> Downbeats, List<float> Ticks) expected, WaveformBeatGridLayout layout, string at)
    {
        Assert.True(expected.Downbeats.SequenceEqual(layout.DownbeatXs.ToArray()),
            $"{at}: downbeats differ ({expected.Downbeats.Count} vs {layout.DownbeatXs.Length})");
        Assert.True(expected.Ticks.SequenceEqual(layout.TickXs.ToArray()),
            $"{at}: ticks differ ({expected.Ticks.Count} vs {layout.TickXs.Length})");
    }

    [Fact]
    public void Draws_the_same_lines_as_the_full_walk_over_random_grids_zooms_and_positions()
    {
        var rng = new Random(20261220);
        var layout = new WaveformBeatGridLayout();
        int frames = 0, lines = 0;
        for (int g = 0; g < 40; g++)
        {
            double seconds = g % 10 == 9 ? 7200 : 60 + rng.NextDouble() * 600;
            var (beats, downbeats) = Grid(rng, 70 + rng.NextDouble() * 110, seconds, rng.NextDouble() * 2 - 0.5);
            double spp = rng.Next(3) switch { 0 => 1.0 / 150, 1 => 1.0 / 100, _ => 0.0125 };
            int totalPeaks = (int)(seconds / spp);
            int frameCount = seconds > 1000 ? 12 : 150; // the old walk is O(beats x downbeats): slow on a 2-hour grid
            for (int k = 0; k < frameCount; k++)
            {
                double ppp = Math.Exp(rng.NextDouble() * Math.Log(500)) / 10; // 0.1 .. 50 peaks per pixel
                int width = rng.Next(2) == 0 ? rng.Next(1, 4000) : 1280;
                double playPosition = rng.NextDouble() * 1.2 - 0.1;              // includes before the start and past the end
                float center = (float)(playPosition * totalPeaks);
                var withDownbeats = k % 7 == 6 ? null : downbeats;           // the no-downbeats (every 4th beat) rule too
                layout.Layout(beats, withDownbeats, spp, center, ppp, width);
                var expected = OldFullWalk(beats, withDownbeats, spp, center, ppp, width);
                AssertSame(expected, layout, $"grid {g} frame {k}");
                frames++;
                lines += expected.Downbeats.Count + expected.Ticks.Count;
            }
        }
        _output.WriteLine($"{frames} frames, {lines} lines, identical floats in identical order");
        Assert.True(lines > 10000);
    }

    [Fact]
    public void Lines_sitting_exactly_on_the_edges_match()
    {
        var layout = new WaveformBeatGridLayout();
        const double spp = 0.01;
        const int width = 1000;
        // Beats placed so their x lands on -2, just inside and just outside both edges.
        var beats = new List<double>();
        foreach (double xTarget in new[] { -2.0001, -2.0, -1.9999, 0.0, 999.0, 1001.9999, 1002.0, 1002.0001 })
            beats.Add((xTarget - width / 2.0 + 50_000) * spp);
        var arr = beats.ToArray();
        Array.Sort(arr);
        layout.Layout(arr, [], spp, 50_000f, 1.0, width);
        AssertSame(OldFullWalk(arr, [], spp, 50_000f, 1.0, width), layout, "edges");
    }

    [Fact]
    public void An_unsorted_or_odd_grid_falls_back_to_the_full_walk()
    {
        var layout = new WaveformBeatGridLayout();
        double[] beats = [5.0, 1.0, 3.0, 2.5, 0.5, double.NaN, 4.0];
        double[] downbeats = [4.0, 1.0];
        foreach (var (spp, ppp) in new[] { (0.01, 1.0), (0.0, 1.0), (-0.01, 1.0), (0.01, 0.0011) })
        {
            layout.Layout(beats, downbeats, spp, 200f, ppp, 800);
            AssertSame(OldFullWalk(beats, downbeats, spp, 200f, ppp, 800), layout, $"spp {spp} ppp {ppp}");
        }
    }

    [Fact]
    public void A_new_grid_array_replaces_the_cached_downbeat_flags()
    {
        var layout = new WaveformBeatGridLayout();
        double[] beats = [1, 2, 3, 4, 5, 6, 7, 8];
        layout.Layout(beats, [1.0, 5.0], 0.01, 400f, 1.0, 1000);
        AssertSame(OldFullWalk(beats, [1.0, 5.0], 0.01, 400f, 1.0, 1000), layout, "first grid");
        double[] nudged = [2.0, 6.0];
        layout.Layout(beats, nudged, 0.01, 400f, 1.0, 1000);
        AssertSame(OldFullWalk(beats, nudged, 0.01, 400f, 1.0, 1000), layout, "second grid");
    }

    public static TheoryData<string, double> Tracks => new()
    {
        { "6-minute track", 360 },
        { "2-hour mix", 7200 },
    };

    /// <summary>Times one deck's frame of beat-grid layout, old full walk vs the windowed walk, at the default zoom
    /// (1280 px wide, 1.5 peaks per pixel at 150 peaks/s, about 13 s on screen), for the commit body.</summary>
    [Trait("Category", "Timing")]
    [Theory]
    [MemberData(nameof(Tracks))]
    public void Windowed_layout_is_much_faster_than_the_full_walk(string name, double seconds)
    {
        var rng = new Random(7);
        var (beats, downbeats) = Grid(rng, 128, seconds, 0.2);
        const double spp = 1.0 / 150;
        const double ppp = 1.5;
        const int width = 1280;
        int totalPeaks = (int)(seconds / spp);
        var layout = new WaveformBeatGridLayout();
        var positions = Enumerable.Range(0, 64).Select(i => (float)(rng.NextDouble() * totalPeaks)).ToArray();

        // Warm up both (JIT, and the layout's one-off per-grid flags).
        foreach (var c in positions.Take(8)) { OldFullWalk(beats, downbeats, spp, c, ppp, width); layout.Layout(beats, downbeats, spp, c, ppp, width); }

        int oldFrames = seconds > 1000 ? 16 : 400;
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < oldFrames; i++) OldFullWalk(beats, downbeats, spp, positions[i % positions.Length], ppp, width);
        double oldUs = sw.Elapsed.TotalMicroseconds / oldFrames;

        const int newFrames = 20_000;
        double newUs = 0;
        long bytes = new AllocationWindows(1).Measure(() =>
        {
            sw.Restart();
            for (int i = 0; i < newFrames; i++) layout.Layout(beats, downbeats, spp, positions[i % positions.Length], ppp, width);
            newUs = sw.Elapsed.TotalMicroseconds / newFrames;
        }).Bytes[0];

        var flagsSw = Stopwatch.StartNew();
        new WaveformBeatGridLayout().Layout(beats, downbeats, spp, positions[0], ppp, width);
        double firstFrameUs = flagsSw.Elapsed.TotalMicroseconds;

        _output.WriteLine($"{name}: {beats.Length} beats, {downbeats.Length} downbeats; full walk {oldUs:F1} us/frame, " +
                          $"windowed {newUs:F2} us/frame ({oldUs / newUs:F0}x), {bytes} B allocated over {newFrames} frames; " +
                          $"first frame of a new grid (flags) {firstFrameUs:F0} us");
        Assert.Equal(0, bytes);
        Assert.True(oldUs / newUs > 10, $"only {oldUs / newUs:F1}x faster");
    }
}
