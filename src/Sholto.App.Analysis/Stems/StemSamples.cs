using Sholto.App.Analysis.Samples;

namespace Sholto.App.Analysis.Stems;

/// <summary>The four decoded stem sample buffers for one track — interleaved
/// stereo float32, one per stem. These only ever travel together: mixing
/// needs all four to be from the same track, at the same decode, in lockstep,
/// so they're carried as one value rather than four loose parameters.
/// <para>The arrays may be pooled and longer than the stems: only the first <see cref="Length"/> samples of each are
/// stem audio. Whoever ends up holding the stems (the deck playing them, or whoever drops them) calls
/// <see cref="Release"/> once, which hands pooled arrays back for the next load.</para></summary>
public sealed record StemSamples(float[] Drums, float[] Vocals, float[] Bass, float[] Other)
{
    private readonly SampleBuffer[] _buffers = [];
    private int _released;

    /// <summary>Stems in pooled buffers; <see cref="Length"/> is the shortest of the four.</summary>
    public StemSamples(SampleBuffer drums, SampleBuffer vocals, SampleBuffer bass, SampleBuffer other)
        : this(drums.Array, vocals.Array, bass.Array, other.Array)
    {
        _buffers = [drums, vocals, bass, other];
        Length = Math.Min(Math.Min(drums.Length, vocals.Length), Math.Min(bass.Length, other.Length));
    }

    /// <summary>Samples (not frames) of stem audio in each array: the shortest stem.</summary>
    public int Length { get; private init; } = Math.Min(Math.Min(Drums.Length, Vocals.Length), Math.Min(Bass.Length, Other.Length));

    /// <summary>Gives the pooled arrays back. Idempotent: only the first call releases.</summary>
    public void Release()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;
        foreach (var buffer in _buffers) buffer.Release();
    }
}
