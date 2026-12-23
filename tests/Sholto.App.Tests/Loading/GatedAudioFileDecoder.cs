using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Tests.Loading;

/// <summary>A decoder whose decode of each file blocks until the test releases that file, so a test chooses the
/// order in which decodes complete.</summary>
internal sealed class GatedAudioFileDecoder : IAudioFileDecoder
{
    private readonly Dictionary<string, ManualResetEventSlim> _gates = [];
    private readonly List<string> _decodes = [];

    /// <summary>How many decodes of <paramref name="filePath"/> have begun.</summary>
    public int DecodesOf(string filePath)
    {
        lock (_decodes) return _decodes.Count(path => path == filePath);
    }

    public float[] Decode(string filePath)
    {
        lock (_decodes) _decodes.Add(filePath);
        GateFor(filePath).Wait(TimeSpan.FromSeconds(10));
        return [0f, 0f, 0f, 0f];
    }

    /// <summary>Let the decode of <paramref name="filePath"/> finish (now, or when it starts).</summary>
    public void Release(string filePath) => GateFor(filePath).Set();

    private ManualResetEventSlim GateFor(string filePath)
    {
        lock (_gates)
        {
            if (!_gates.TryGetValue(filePath, out var gate)) _gates[filePath] = gate = new ManualResetEventSlim(false);
            return gate;
        }
    }

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
}
