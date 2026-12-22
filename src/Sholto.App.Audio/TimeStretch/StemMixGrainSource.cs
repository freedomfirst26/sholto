using System.Numerics;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.TimeStretch;

/// <summary>
/// A <see cref="IGrainSource"/> over the four in-memory stems of a <see cref="StemMixDataProvider"/>: each read
/// is the gain-weighted stem sum, so the Key lock stretcher runs once per deck, not once per stem.
/// <para>While a loop is set (<see cref="SetMix"/> with a loop, done once per buffer when the buffer starts
/// inside it), a frame at or past loop-out is mapped back by whole loop periods, so grains read straight
/// through the loop. The first <c>fadeFrames</c> frames after each seam blend the track's natural
/// continuation past loop-out into the audio from loop-in, as the vinyl path's wrap crossfade does: the
/// looped stream has no hard edit anywhere, so no grain can carry a click across the seam.</para>
/// <para>Audio-thread only: <see cref="SetMix"/> and <see cref="ReadFrames"/> allocate nothing and take no
/// locks. Explicit constructor: it builds the stem array once.</para>
/// </summary>
public sealed class StemMixGrainSource : IGrainSource
{
    private readonly float[][] _stems;
    private readonly int _frameCount;

    private float _g0 = 1f, _g1 = 1f, _g2 = 1f, _g3 = 1f;
    private bool _looping;
    private long _loopStart;   // frames
    private long _loopEnd;     // frames, exclusive
    private int _fadeFrames;

    /// <param name="drums">Interleaved stereo stem; the four stems are read up to the shortest one.</param>
    public StemMixGrainSource(float[] drums, float[] vocals, float[] bass, float[] other)
        : this(drums, vocals, bass, other, Math.Min(Math.Min(drums.Length, vocals.Length), Math.Min(bass.Length, other.Length)))
    {
    }

    /// <param name="length">Samples of stem audio in each array (pooled arrays can be longer).</param>
    public StemMixGrainSource(float[] drums, float[] vocals, float[] bass, float[] other, int length)
    {
        _stems = [drums, vocals, bass, other];
        _frameCount = length / 2;
    }

    public int FrameCount => _frameCount;

    /// <summary>Snapshot the stem gains and the loop (frames; no loop when <paramref name="looping"/> is false)
    /// for the reads of one buffer. <paramref name="fadeFrames"/> is the seam crossfade length.</summary>
    public void SetMix(float g0, float g1, float g2, float g3, bool looping, long loopStartFrame, long loopEndFrame,
        int fadeFrames)
    {
        _g0 = g0;
        _g1 = g1;
        _g2 = g2;
        _g3 = g3;
        _looping = looping && loopEndFrame > loopStartFrame;
        _loopStart = loopStartFrame;
        _loopEnd = loopEndFrame;
        _fadeFrames = (int)Math.Max(0, Math.Min(fadeFrames, loopEndFrame - loopStartFrame));
    }

    public void ReadFrames(long startFrame, Span<float> dst)
    {
        int frames = dst.Length / 2;
        int done = 0;
        while (done < frames)
        {
            long f = startFrame + done;
            int remaining = frames - done;
            var slice = dst.Slice(done * 2);

            if (!_looping || f < _loopEnd)
            {
                // Straight source: up to loop-out when looping (and still before it), otherwise to the end.
                int run = remaining;
                if (_looping) run = (int)Math.Min(run, _loopEnd - f);
                MixRun(f, slice[..(run * 2)]);
                done += run;
                continue;
            }

            // Past loop-out: map back by whole periods; k frames after the seam.
            long period = _loopEnd - _loopStart;
            long k = (f - _loopEnd) % period;
            long mapped = _loopStart + k;
            if (k < _fadeFrames)
            {
                int run = (int)Math.Min(remaining, _fadeFrames - k);
                SeamRun(mapped, k, slice[..(run * 2)]);
                done += run;
            }
            else
            {
                int run = (int)Math.Min(remaining, period - k);
                MixRun(mapped, slice[..(run * 2)]);
                done += run;
            }
        }
    }

    /// <summary>Gain-weighted stem sum of the frames [<paramref name="first"/>, first + dst frames), silence
    /// outside the stems.</summary>
    private void MixRun(long first, Span<float> dst)
    {
        long frames = dst.Length / 2;
        long from = Math.Max(first, 0);
        long to = Math.Min(first + frames, _frameCount);
        if (to <= from)
        {
            dst.Clear();
            return;
        }

        int lead = (int)(from - first) * 2;
        int count = (int)(to - from) * 2;
        dst[..lead].Clear();
        dst[(lead + count)..].Clear();

        int offset = (int)from * 2;
        var a0 = new ReadOnlySpan<float>(_stems[0], offset, count);
        var a1 = new ReadOnlySpan<float>(_stems[1], offset, count);
        var a2 = new ReadOnlySpan<float>(_stems[2], offset, count);
        var a3 = new ReadOnlySpan<float>(_stems[3], offset, count);
        var d = dst.Slice(lead, count);
        float g0 = _g0, g1 = _g1, g2 = _g2, g3 = _g3;
        var vg0 = new Vector<float>(g0);
        var vg1 = new Vector<float>(g1);
        var vg2 = new Vector<float>(g2);
        var vg3 = new Vector<float>(g3);
        int width = Vector<float>.Count;
        int vectorEnd = count - count % width;
        int i = 0;
        for (; i < vectorEnd; i += width)
        {
            var sum = new Vector<float>(a0[i..]) * vg0 + new Vector<float>(a1[i..]) * vg1
                    + new Vector<float>(a2[i..]) * vg2 + new Vector<float>(a3[i..]) * vg3;
            sum.CopyTo(d[i..]);
        }
        for (; i < count; i++)
            d[i] = a0[i] * g0 + a1[i] * g1 + a2[i] * g2 + a3[i] * g3;
    }

    /// <summary>The frames just after a seam: the natural continuation past loop-out fades out while the audio
    /// from loop-in (<paramref name="mapped"/>, <paramref name="k"/> frames after the seam) fades in.</summary>
    private void SeamRun(long mapped, long k, Span<float> dst)
    {
        int frames = dst.Length / 2;
        float invFade = 1f / _fadeFrames;
        for (int j = 0; j < frames; j++)
        {
            float t = (k + j) * invFade;
            long fresh = mapped + j;
            long tail = _loopEnd + k + j;
            dst[2 * j] = Mix(fresh, 0) * t + Mix(tail, 0) * (1f - t);
            dst[2 * j + 1] = Mix(fresh, 1) * t + Mix(tail, 1) * (1f - t);
        }
    }

    /// <summary>One channel of one frame of the gain-weighted stem sum; silence outside the stems.</summary>
    private float Mix(long frame, int channel)
    {
        if (frame < 0 || frame >= _frameCount) return 0f;
        int idx = (int)frame * 2 + channel;
        return _stems[0][idx] * _g0 + _stems[1][idx] * _g1 + _stems[2][idx] * _g2 + _stems[3][idx] * _g3;
    }
}
