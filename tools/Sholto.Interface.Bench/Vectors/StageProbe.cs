using Sholto.App.Audio.Effects;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>A DSP small enough to write again in any language, with state a reset visibly clears:
/// <c>y = 0.5 x + 0.5 previous x</c>, per channel.</summary>
internal sealed class StageProbe(int channels, bool skipAtMixZero) : IEffectDsp
{
    private readonly float[] _previous = new float[channels];

    public int Resets { get; private set; }

    public bool SkipDspAtMixZero { get; } = skipAtMixZero;

    public void ProcessBuffer(Span<float> buffer, int channels)
    {
        for (int i = 0; i < buffer.Length; i++)
        {
            float x = buffer[i];
            buffer[i] = 0.5f * x + 0.5f * _previous[i % channels];
            _previous[i % channels] = x;
        }
    }

    public void ResetState()
    {
        Array.Clear(_previous);
        Resets++;
    }
}
