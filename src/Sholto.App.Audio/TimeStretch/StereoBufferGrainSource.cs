namespace Sholto.App.Audio.TimeStretch;

/// <summary>A <see cref="IGrainSource"/> over one in-memory interleaved stereo track buffer. Copies the
/// requested frames and pads with zeros where the request runs off either end.</summary>
public sealed class StereoBufferGrainSource(float[] interleaved) : IGrainSource
{
    private readonly float[] _interleaved = interleaved;

    public int FrameCount => _interleaved.Length / 2;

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
