using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Tests.Loading;

/// <summary>Decodes nothing: returns a fixed buffer, or throws, and remembers what it was asked to decode.</summary>
internal sealed class FakeAudioFileDecoder(Exception? failure = null) : IAudioFileDecoder
{
    private readonly Exception? _failure = failure;
    private readonly List<string> _decoded = [];

    public IReadOnlyList<string> Decoded
    {
        get { lock (_decoded) return [.. _decoded]; }
    }

    /// <summary>The one file the failure is for; null (the default) fails every file.</summary>
    public string? FailsOnlyOn { get; init; }

    public float[] Decode(string filePath)
    {
        lock (_decoded) _decoded.Add(filePath);
        if (_failure is not null && (FailsOnlyOn is null || FailsOnlyOn == filePath)) throw _failure;
        return [0f, 0f, 0f, 0f];
    }

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
}
