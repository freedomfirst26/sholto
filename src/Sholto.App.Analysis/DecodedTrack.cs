using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis;

/// <summary>
/// Completely describes a decoded track: its identity (the file path, used as
/// the cache key), its decoded samples, and everything needed to interpret
/// that buffer — the sample rate and channel count it was decoded at.
/// </summary>
public sealed record DecodedTrack
{
    private readonly Lazy<float[]> _samples;

    public DecodedTrack(string filePath, float[] stereoSamples, int sampleRate, int channels)
        : this(filePath, new AudioSamples(new PooledBuffer<float>(stereoSamples), sampleRate, channels))
    {
    }

    /// <summary>A track over decoded audio. Its exact sample array is only made when an analyser first asks for it: a load whose
    /// analysis all comes from the cache then never copies the deck's pooled buffer at all.</summary>
    public DecodedTrack(string filePath, AudioSamples audio)
    {
        FilePath = filePath;
        Audio = audio;
        _samples = new Lazy<float[]>(audio.Samples.ToExactArray, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public string FilePath { get; }

    /// <summary>The decoded audio, borrowed: a <see cref="DecodedTrack"/> never retains or releases it.</summary>
    public AudioSamples Audio { get; }

    /// <summary>Interleaved samples, exactly the track's length.</summary>
    public float[] StereoSamples => _samples.Value;

    public int SampleRate => Audio.SampleRate;

    public int Channels => Audio.Channels;
}
