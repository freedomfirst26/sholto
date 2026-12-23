using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using System.Collections.Concurrent;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests.BatchAnalysis;

/// <summary>An <see cref="IAudioFileDecoder"/> that returns a few silent frames and counts calls per path.</summary>
internal sealed class CountingDecoder : IAudioFileDecoder
{
    private readonly ConcurrentDictionary<string, int> _calls = new();

    public int CallsFor(string path) => _calls.GetValueOrDefault(path);

    public float[] Decode(string filePath)
    {
        _calls.AddOrUpdate(filePath, 1, (_, n) => n + 1);
        return new float[8];
    }

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
}
