using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Analysis.Samples;

/// <summary>Decoded interleaved PCM and what it is: the samples, their rate and how many channels they interleave. Whoever is
/// handed one owns one reference to <see cref="Samples"/>.</summary>
public sealed record AudioSamples(PooledBuffer<float> Samples, int SampleRate, int Channels)
{
    /// <summary>Sample frames: one sample per channel each.</summary>
    public int Frames => Samples.Length / Channels;
}
