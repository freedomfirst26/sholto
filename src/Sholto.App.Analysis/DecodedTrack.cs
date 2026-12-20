namespace Sholto.App.Analysis;

/// <summary>
/// Completely describes a decoded track: its identity (the file path, used as
/// the cache key), its decoded samples, and everything needed to interpret
/// that buffer — the sample rate and channel count it was decoded at.
/// </summary>
public sealed record DecodedTrack
{
    private readonly Lazy<float[]> _samples;

    public DecodedTrack(string FilePath, float[] StereoSamples, int SampleRate, int Channels)
        : this(FilePath, () => StereoSamples, SampleRate, Channels)
    {
    }

    /// <summary>A track whose exact sample array is only made when an analyser first asks for it: a load whose analysis
    /// all comes from the cache then never copies the deck's pooled buffer at all.</summary>
    public DecodedTrack(string filePath, Func<float[]> samples, int sampleRate, int channels)
    {
        FilePath = filePath;
        _samples = new Lazy<float[]>(samples, LazyThreadSafetyMode.ExecutionAndPublication);
        SampleRate = sampleRate;
        Channels = channels;
    }

    public string FilePath { get; }

    /// <summary>Interleaved samples, exactly the track's length.</summary>
    public float[] StereoSamples => _samples.Value;

    public int SampleRate { get; }

    public int Channels { get; }
}
