using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>Interleaved stereo in an array, silent outside it.</summary>
internal sealed class ArrayGrainSource(float[] samples) : IGrainSource
{
    private readonly float[] _samples = samples;

    public int FrameCount => _samples.Length / 2;

    public void ReadFrames(long startFrame, Span<float> dst)
    {
        for (int i = 0; i < dst.Length; i++)
        {
            long at = startFrame * 2 + i;
            dst[i] = at >= 0 && at < _samples.Length ? _samples[at] : 0f;
        }
    }
}
