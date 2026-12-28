using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Tempo;

/// <summary>Tempo-derived arithmetic. Control-thread only.</summary>
public interface ITempoMath
{
    /// <summary>Beat count at a tempo to a sample count, clamped to
    /// <c>[1, capacityFrames - 1]</c>.</summary>
    int BeatsToSamples(double beats, double bpm, int sampleRate, int capacityFrames);

    /// <summary>One-pole ramp coefficient for a ~5 ms gain smoothing.</summary>
    float FiveMsGainAlpha(int sampleRate);
}
