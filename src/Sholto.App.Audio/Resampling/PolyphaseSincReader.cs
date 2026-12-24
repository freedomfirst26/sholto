using System.Runtime.Intrinsics;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Resampling;

/// <summary>
/// The vinyl-speed read of both in-memory providers (<see cref="ScratchDataProvider"/>,
/// <see cref="StemMixDataProvider"/>): every output frame is the <see cref="SincKernel"/>'s windowed sinc of the
/// source around a fractional read position, so a pitched or scratched deck keeps its top end (no linear
/// interpolation roll-off) and folds nothing back down. Above 1x the kernel is stretched by the speed, its
/// cutoff dropping with it, so a fast forward fling or backspin is band-limited to the output Nyquist.
/// <para>It reads from an <see cref="IGrainSource"/>: the track buffer, or the gain-weighted stem sum, so the
/// filter runs once per deck after the stems are summed, not once per stem. Each block of up to
/// <see cref="BlockFrames"/> output frames reads the source span it needs once into a de-interleaved window,
/// then runs the filter from it with Vector256 multiply-adds (no fused multiply-add, so a render is
/// bit-identical run to run).</para>
/// <para>The speed moves linearly from <c>startSpeed</c> to <c>endSpeed</c> across a buffer, as the providers'
/// reads always have: frame n of the buffer is read at the current position, which then advances by
/// <c>start + (end - start)·(n + 1) / rampFrames</c>. Reverse past the start of the track is silence pinned
/// at 0; forward stops at the boundary (loop-out or end of track).</para>
/// <para>One per provider; audio-thread only. Allocates nothing after construction and takes no locks.
/// Explicit constructor: it sizes the work buffers.</para>
/// </summary>
public sealed class PolyphaseSincReader
{
    /// <summary>Output frames filtered per source window.</summary>
    public const int BlockFrames = 256;

    private readonly SincKernel _kernel;
    private readonly int _taps;
    private readonly int _half;
    private readonly int _phases;
    private readonly float _maxSpeed; // the window is sized for reads up to this speed
    private readonly int _capacity;   // window frames

    // Per-block read plan: position and step of each output frame (NaN step = silent frame).
    private readonly double[] _positions = new double[BlockFrames];
    private readonly float[] _steps = new float[BlockFrames];

    // The block's source window: interleaved as read, then split per channel.
    private readonly float[] _interleaved;
    private readonly float[] _left;
    private readonly float[] _right;

    public PolyphaseSincReader(SincKernel kernel, IOptions<VarispeedOptions> options)
    {
        _kernel = kernel;
        _taps = kernel.Taps;
        _half = kernel.Taps / 2;
        _phases = kernel.Phases;
        double maxSpeed = Math.Max(1.0, Math.Abs(options.Value.MaxSpeed));
        _maxSpeed = (float)maxSpeed;
        // A block spans at most BlockFrames·maxSpeed source frames, plus the stretched kernel either side.
        _capacity = (int)Math.Ceiling((BlockFrames + kernel.Taps + 2) * maxSpeed) + kernel.Taps + 8;
        _interleaved = new float[_capacity * 2];
        _left = new float[_capacity];
        _right = new float[_capacity];
    }

    /// <summary>Fill up to <paramref name="maxFrames"/> frames of <paramref name="output"/> (interleaved stereo)
    /// from <paramref name="source"/>, starting at <paramref name="srcFrame"/> and advancing it. The speed ramps
    /// from <paramref name="startSpeed"/> to <paramref name="endSpeed"/> over the whole buffer of
    /// <paramref name="rampFrames"/> frames, of which this call starts at <paramref name="rampOffset"/>.
    /// Forward reading stops once the position reaches <paramref name="boundaryFrame"/> or
    /// <paramref name="maxSrcFrame"/>. Returns frames written.
    /// <para>Never throws and never reads outside its buffers, whatever the speed or position: this runs inside the
    /// audio callback, where an exception ends the app. A speed or position it cannot read at is silence, with the
    /// position left alone.</para></summary>
    public int Read(IGrainSource source, Span<float> output, int maxFrames, float startSpeed, float endSpeed,
        int rampOffset, int rampFrames, ref double srcFrame, double boundaryFrame, int maxSrcFrame)
    {
        // Written so that a NaN fails every comparison and lands here too.
        if (!(Math.Abs(startSpeed) <= _maxSpeed && Math.Abs(endSpeed) <= _maxSpeed && Math.Abs(srcFrame) <= int.MaxValue))
        {
            output[..(maxFrames * 2)].Clear();
            return maxFrames;
        }

        int written = 0;
        while (written < maxFrames)
        {
            int planned = Plan(maxFrames - written, startSpeed, endSpeed, rampOffset + written, rampFrames,
                ref srcFrame, boundaryFrame, maxSrcFrame, out bool stopped);
            Render(source, output.Slice(written * 2, planned * 2), planned);
            written += planned;
            if (stopped) break;
        }
        return written;
    }

    /// <summary>Lay out the next block: each frame's read position and step, stopping at the forward boundary
    /// or when the window would overflow.</summary>
    private int Plan(int maxFrames, float startSpeed, float endSpeed, int rampOffset, int rampFrames,
        ref double srcFrame, double boundaryFrame, int maxSrcFrame, out bool stopped)
    {
        stopped = false;
        int count = Math.Min(maxFrames, BlockFrames);
        double lo = double.MaxValue, hi = double.MinValue;
        float widest = 1f;
        for (int of = 0; of < count; of++)
        {
            float step = startSpeed + (endSpeed - startSpeed) * ((rampOffset + of + 1) / (float)rampFrames);
            if (step < 0f)
            {
                if (srcFrame <= 0.0 || maxSrcFrame < 0)
                {
                    _positions[of] = 0.0;
                    _steps[of] = float.NaN;
                    srcFrame = 0.0;
                    continue;
                }
            }
            else if (srcFrame >= boundaryFrame || srcFrame >= maxSrcFrame)
            {
                stopped = true;
                return of;
            }

            double nlo = Math.Min(lo, srcFrame), nhi = Math.Max(hi, srcFrame);
            float nwidest = Math.Max(widest, Math.Abs(step));
            if (Span(nlo, nhi, nwidest) > _capacity) return of;
            lo = nlo;
            hi = nhi;
            widest = nwidest;

            _positions[of] = srcFrame;
            _steps[of] = step;
            srcFrame = Math.Max(0.0, srcFrame + step);
        }
        return count;
    }

    /// <summary>Window frames needed to filter reads between <paramref name="lo"/> and <paramref name="hi"/> with
    /// steps up to <paramref name="widest"/>.</summary>
    private long Span(double lo, double hi, float widest) =>
        (long)(Math.Floor(hi) - Math.Floor(lo)) + 2L * Reach(widest) + 4;

    /// <summary>Source frames the kernel reaches either side of a read at step <paramref name="width"/>
    /// (plus one vector of spare taps for the stretched read's rounding up).</summary>
    private int Reach(float width) => (int)Math.Ceiling(_half * Math.Max(1f, width)) + 1 + Vector256<float>.Count;

    /// <summary>Filter the planned frames into <paramref name="output"/>.</summary>
    private void Render(IGrainSource source, Span<float> output, int frames)
    {
        if (frames == 0) return;

        double lo = double.MaxValue, hi = double.MinValue;
        float widest = 1f;
        for (int of = 0; of < frames; of++)
        {
            float step = _steps[of];
            if (float.IsNaN(step)) continue;
            lo = Math.Min(lo, _positions[of]);
            hi = Math.Max(hi, _positions[of]);
            widest = Math.Max(widest, Math.Abs(step));
        }
        if (lo > hi)
        {
            output.Clear();
            return;
        }

        int reach = Reach(widest);
        long windowStart = (long)Math.Floor(lo) - reach;
        int windowFrames = (int)((long)Math.Floor(hi) + reach + 2 - windowStart);
        source.ReadFrames(windowStart, _interleaved.AsSpan(0, windowFrames * 2));
        for (int i = 0; i < windowFrames; i++)
        {
            _left[i] = _interleaved[i * 2];
            _right[i] = _interleaved[i * 2 + 1];
        }

        for (int of = 0; of < frames; of++)
        {
            float step = _steps[of];
            int o = of * 2;
            if (float.IsNaN(step))
            {
                output[o] = 0f;
                output[o + 1] = 0f;
                continue;
            }
            double pos = _positions[of] - windowStart;
            float width = Math.Abs(step);
            if (width <= 1f) FilterFrame(pos, output, o);
            else FilterStretchedFrame(pos, width, output, o);
        }
    }

    /// <summary>One frame at up to 1x: the polyphase row for the read's fraction, blended with the next one,
    /// over <see cref="SincKernel.Taps"/> window frames.</summary>
    private void FilterFrame(double pos, Span<float> output, int o)
    {
        int i0 = (int)Math.Floor(pos);
        float scaled = (float)(pos - i0) * _phases;
        int p = Math.Min((int)scaled, _phases - 1);
        var t = Vector256.Create(scaled - p);
        int first = i0 - _half + 1;

        var rows = new ReadOnlySpan<float>(_kernel.Rows, p * _taps, _taps);
        var deltas = new ReadOnlySpan<float>(_kernel.RowDeltas, p * _taps, _taps);
        var left = new ReadOnlySpan<float>(_left, first, _taps);
        var right = new ReadOnlySpan<float>(_right, first, _taps);
        var accL = Vector256<float>.Zero;
        var accR = Vector256<float>.Zero;
        for (int k = 0; k < _taps; k += Vector256<float>.Count)
        {
            var weight = Vector256.Create(rows[k..]) + Vector256.Create(deltas[k..]) * t;
            accL += weight * Vector256.Create(left[k..]);
            accR += weight * Vector256.Create(right[k..]);
        }
        output[o] = Vector256.Sum(accL);
        output[o + 1] = Vector256.Sum(accR);
    }

    /// <summary>One frame faster than 1x: the kernel stretched by <paramref name="width"/> (cutoff divided by
    /// it), read from the fine table eight taps at a time, normalised by its weight sum so DC still passes exactly.
    /// Taps past the kernel's ends clamp onto its zero ends.
    /// The table reads are ordinary checked array reads, not an Avx2 gather: a gather follows any index it is given,
    /// and a wild one takes the whole app down.</summary>
    private void FilterStretchedFrame(double pos, float width, Span<float> output, int o)
    {
        float extent = _half * width;
        int first = (int)Math.Floor(pos - extent) + 1;
        int last = (int)Math.Floor(pos + extent);
        int lanes = Vector256<float>.Count;
        int count = (last - first + lanes) / lanes * lanes;   // whole vectors; the extra taps weigh 0
        float perFrame = _phases / width;                     // fine-table steps per source frame
        float x0 = (float)((first - pos) * perFrame) + _half * _phases;
        float fineLast = _kernel.Fine.Length - 2;

        var step = Vector256.Create(perFrame);
        var lane = Vector256.Create(0f, 1f, 2f, 3f, 4f, 5f, 6f, 7f);
        var lo = Vector256<float>.Zero;
        var hi = Vector256.Create(fineLast);
        var accW = Vector256<float>.Zero;
        var accL = Vector256<float>.Zero;
        var accR = Vector256<float>.Zero;
        ReadOnlySpan<float> fine = _kernel.Fine;
        var lastRow = Vector256.Create((uint)(fine.Length - 2));
        for (int k = 0; k < count; k += lanes)
        {
            // The Native forms on purpose. On AVX-512 the portable ones carry fix-up tables (0x88 in ConvertToInt32) that
            // read as denormal floats. The JIT runs on the thread that first calls this method; on the audio thread,
            // where miniaudio sets denormals-are-zero, it took such a table for zero and emitted code giving
            // int.MinValue. x is finite and clamped to the table here, so there is nothing to fix up.
            var x = Vector256.MinNative(Vector256.MaxNative(Vector256.Create(x0 + k * perFrame) + lane * step, lo), hi);
            var j = Vector256.ConvertToInt32Native(x);
            var f = x - Vector256.ConvertToSingle(j);
            // Every index is inside the table already (clamped above); should one ever not be, these taps weigh 0.
            if (Vector256.GreaterThanAny(j.AsUInt32(), lastRow)) continue;
            int j0 = j.GetElement(0), j1 = j.GetElement(1), j2 = j.GetElement(2), j3 = j.GetElement(3);
            int j4 = j.GetElement(4), j5 = j.GetElement(5), j6 = j.GetElement(6), j7 = j.GetElement(7);
            var w0 = Vector256.Create(fine[j0], fine[j1], fine[j2], fine[j3], fine[j4], fine[j5], fine[j6], fine[j7]);
            var w1 = Vector256.Create(fine[j0 + 1], fine[j1 + 1], fine[j2 + 1], fine[j3 + 1],
                fine[j4 + 1], fine[j5 + 1], fine[j6 + 1], fine[j7 + 1]);
            var w = w0 + f * (w1 - w0);
            accW += w;
            accL += w * Vector256.Create(new ReadOnlySpan<float>(_left, first + k, lanes));
            accR += w * Vector256.Create(new ReadOnlySpan<float>(_right, first + k, lanes));
        }
        float sumW = Vector256.Sum(accW);
        float scale = sumW != 0f ? 1f / sumW : 0f;
        output[o] = Vector256.Sum(accL) * scale;
        output[o + 1] = Vector256.Sum(accR) * scale;
    }
}
