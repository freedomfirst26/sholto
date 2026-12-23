using Sholto.App.Analysis.Pooling;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>A decode strategy that claims every extension it is given, records its calls, and returns a
/// one-sample marker (or throws).</summary>
internal sealed class DecodeStub(float marker, IReadOnlySet<string> extensions, bool fails = false) : IAudioDecodeStrategy
{
    private readonly float _marker = marker;
    private readonly IReadOnlySet<string> _extensions = extensions;
    private readonly bool _fails = fails;

    public int Calls { get; private set; }

    public bool CanDecode(string extension) => _extensions.Contains(extension);

    public float[] Decode(string filePath)
    {
        Calls++;
        if (_fails) throw new InvalidOperationException("stub decode failed");
        return [_marker];
    }

    public PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool) => pool.Adopt(Decode(filePath));
}
