namespace Sholto.App.Audio.TimeStretch;

/// <summary>A <see cref="IGrainSource"/> over one in-memory interleaved stereo track buffer. Copies the
/// requested frames and pads with zeros where the request runs off either end. Reads only the first
/// <paramref name="length"/> samples: a pooled buffer can be longer than its track.</summary>
public sealed class StereoBufferGrainSource(float[] interleaved, int length) : IGrainSource
{
    private readonly float[] _interleaved = interleaved;
    private readonly int _frameCount = length / 2;

    public StereoBufferGrainSource(float[] interleaved) : this(interleaved, interleaved.Length)
    {
    }

    public int FrameCount => _frameCount;

    public void ReadFrames(long startFrame, Span<float> dst)
    {
        long frames = dst.Length / 2;
        long first = Math.Max(startFrame, 0);
        long last = Math.Min(startFrame + frames, FrameCount);
        if (last <= first)
        {
            dst.Clear();
            return;
        }

        int lead = (int)(first - startFrame) * 2;
        int count = (int)(last - first) * 2;
        dst[..lead].Clear();
        _interleaved.AsSpan((int)first * 2, count).CopyTo(dst.Slice(lead, count));
        dst[(lead + count)..].Clear();
    }
}
