namespace Sholto.Interface.MainUI.Controls;

/// <summary>
/// Where the waveform's full-height downbeat lines and short beat ticks go this frame, in screen x. Only the visible
/// window is walked: a binary search finds the first beat (and downbeat) near the left edge and the walk stops past
/// the right edge, so a frame costs O(log n + visible) instead of every beat times every downbeat. Whether a beat is
/// a downbeat (within <see cref="DedupeToleranceSec"/> of one) is worked out once per grid, not per frame.
///
/// The x of every line uses exactly the arithmetic the blit always used (float column, float centre, divided by
/// peaks per pixel, plus half the width) and the same edge test, so the output is the same floats in the same order
/// as a walk over the whole grid. The search window is padded (see <see cref="Window"/>) so float rounding can never
/// drop a line the full walk would draw. An unsorted grid (none is expected) falls back to the full walk.
///
/// Grids are treated as immutable: a new grid arrives as a new array (the per-grid flags are cached by reference).
/// Render-thread only, owned by one <see cref="WaveformBlitOperation"/>; the x buffers are reused between frames.
/// </summary>
internal sealed class WaveformBeatGridLayout
{
    /// <summary>A beat this close to a downbeat is that downbeat (already drawn full height). In seconds rather than
    /// rounded columns so a tick never drifts off its downbeat line at high zoom.</summary>
    private const double DedupeToleranceSec = 0.001;

    /// <summary>Lines this far outside the control (in pixels) are still drawn, so a line half off an edge shows.</summary>
    private const float EdgeMarginPx = 2f;

    private double[]? _flagsBeats;
    private double[]? _flagsDownbeats;
    private bool[] _isDownbeat = [];
    private bool _beatsSorted;
    private bool _downbeatsSorted;

    private float[] _downbeatXs = new float[64];
    private int _downbeatCount;
    private float[] _tickXs = new float[256];
    private int _tickCount;

    /// <summary>Screen x of each downbeat line to draw this frame, left to right.</summary>
    public ReadOnlySpan<float> DownbeatXs => _downbeatXs.AsSpan(0, _downbeatCount);

    /// <summary>Screen x of each beat tick (beats that are not downbeats) to draw this frame, left to right.</summary>
    public ReadOnlySpan<float> TickXs => _tickXs.AsSpan(0, _tickCount);

    /// <summary>Lays out one frame. <paramref name="centerPeak"/> is the play position in reference peaks (the
    /// playhead's column), <paramref name="peaksPerPixel"/> how many peaks one screen pixel shows.</summary>
    public void Layout(double[]? beats, double[]? downbeats, double secondsPerPeak, float centerPeak, double peaksPerPixel, int width)
    {
        _downbeatCount = 0;
        _tickCount = 0;
        if (beats is not { Length: > 0 } && downbeats is not { Length: > 0 }) return;
        Refresh(beats, downbeats);

        if (downbeats is { Length: > 0 })
        {
            var (from, to) = Window(downbeats, _downbeatsSorted, secondsPerPeak, centerPeak, peaksPerPixel, width);
            for (int i = from; i < to; i++)
            {
                float beatCol = (float)(downbeats[i] / secondsPerPeak);
                float x = (float)((beatCol - centerPeak) / peaksPerPixel) + width / 2f;
                if (x >= -EdgeMarginPx && x < width + EdgeMarginPx) Add(ref _downbeatXs, ref _downbeatCount, x);
            }
        }

        if (beats is { Length: > 0 })
        {
            var (from, to) = Window(beats, _beatsSorted, secondsPerPeak, centerPeak, peaksPerPixel, width);
            for (int i = from; i < to; i++)
            {
                if (_isDownbeat[i]) continue;
                float beatCol = (float)(beats[i] / secondsPerPeak);
                float x = (float)((beatCol - centerPeak) / peaksPerPixel) + width / 2f;
                if (x >= -EdgeMarginPx && x < width + EdgeMarginPx) Add(ref _tickXs, ref _tickCount, x);
            }
        }
    }

    /// <summary>The index range [from, to) of <paramref name="times"/> that can land on screen: every index outside
    /// it fails the edge test. The window is padded by a pixel's worth of peaks plus a relative 1e-5 of the column
    /// (float columns round at about 6e-8 relative), so rounding cannot push a drawn line outside it.</summary>
    private (int From, int To) Window(double[] times, bool sorted, double secondsPerPeak, float centerPeak, double peaksPerPixel, int width)
    {
        if (!sorted || !(secondsPerPeak > 0) || !(peaksPerPixel > 0) || !double.IsFinite(secondsPerPeak) || !float.IsFinite(centerPeak))
            return (0, times.Length);

        double halfSpan = peaksPerPixel * (width / 2.0 + EdgeMarginPx);
        double loCol = centerPeak - halfSpan;
        double hiCol = centerPeak + halfSpan;
        double slack = peaksPerPixel + 1.0 + 1e-5 * (Math.Abs(loCol) + Math.Abs(hiCol));
        double loSec = (loCol - slack) * secondsPerPeak;
        double hiSec = (hiCol + slack) * secondsPerPeak;

        int from = LowerBound(times, loSec);
        int to = from;
        while (to < times.Length && times[to] <= hiSec) to++;
        return (from, to);
    }

    /// <summary>First index whose time is at or after <paramref name="value"/> (the length if none).</summary>
    private int LowerBound(double[] sorted, double value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (sorted[mid] < value) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    /// <summary>Recomputes the per-grid facts when a new grid arrives: sortedness and which beats are downbeats.</summary>
    private void Refresh(double[]? beats, double[]? downbeats)
    {
        if (ReferenceEquals(beats, _flagsBeats) && ReferenceEquals(downbeats, _flagsDownbeats)) return;
        _flagsBeats = beats;
        _flagsDownbeats = downbeats;
        _beatsSorted = beats is not null && IsSorted(beats);
        _downbeatsSorted = downbeats is not null && IsSorted(downbeats);

        int n = beats?.Length ?? 0;
        _isDownbeat = n == 0 ? [] : new bool[n];
        for (int i = 0; i < n; i++)
        {
            double bt = beats![i];
            _isDownbeat[i] = downbeats is { Length: > 0 }
                ? (_downbeatsSorted ? NearSorted(downbeats, bt) : NearAny(downbeats, bt))
                : (i % 4) == 0;
        }
    }

    /// <summary>A downbeat within the tolerance of <paramref name="beat"/>, found from a binary search; the test
    /// itself is the same as <see cref="NearAny"/>'s, only fewer candidates are tried.</summary>
    private bool NearSorted(double[] downbeats, double beat)
    {
        for (int j = LowerBound(downbeats, beat - 2 * DedupeToleranceSec); j < downbeats.Length && downbeats[j] <= beat + 2 * DedupeToleranceSec; j++)
            if (Math.Abs(downbeats[j] - beat) < DedupeToleranceSec) return true;
        return false;
    }

    private bool NearAny(double[] downbeats, double beat)
    {
        foreach (var dt in downbeats)
            if (Math.Abs(dt - beat) < DedupeToleranceSec) return true;
        return false;
    }

    private bool IsSorted(double[] times)
    {
        for (int i = 1; i < times.Length; i++)
            if (!(times[i] >= times[i - 1])) return false;
        return times.Length == 0 || !double.IsNaN(times[0]);
    }

    private void Add(ref float[] xs, ref int count, float x)
    {
        if (count == xs.Length) Array.Resize(ref xs, xs.Length * 2);
        xs[count++] = x;
    }
}
