using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Analysis.Stems;

/// <summary>The four decoded stem sample buffers for one track — interleaved
/// stereo float32, one per stem. These only ever travel together: mixing
/// needs all four to be from the same track, at the same decode, in lockstep,
/// so they're carried as one value rather than four loose parameters.
/// <para>Only the first <see cref="Length"/> samples of each are played. Whoever ends up holding the stems (the deck playing
/// them, or whoever drops them) calls <see cref="Release"/> once, which hands pooled arrays back for the next load.</para></summary>
public sealed class StemSamples
{
    private int _released;

    /// <summary>Stems in plain arrays that belong to no pool.</summary>
    public StemSamples(float[] drums, float[] vocals, float[] bass, float[] other)
        : this(new PooledBuffer<float>(drums), new PooledBuffer<float>(vocals), new PooledBuffer<float>(bass), new PooledBuffer<float>(other))
    {
    }

    /// <summary>Stems in (pooled) buffers; takes the caller's reference to each.</summary>
    public StemSamples(PooledBuffer<float> drums, PooledBuffer<float> vocals, PooledBuffer<float> bass, PooledBuffer<float> other)
    {
        Drums = drums;
        Vocals = vocals;
        Bass = bass;
        Other = other;
        Length = Math.Min(Math.Min(drums.Length, vocals.Length), Math.Min(bass.Length, other.Length));
    }

    public PooledBuffer<float> Drums { get; }
    public PooledBuffer<float> Vocals { get; }
    public PooledBuffer<float> Bass { get; }
    public PooledBuffer<float> Other { get; }

    /// <summary>Samples (not frames) of stem audio in each buffer: the shortest stem.</summary>
    public int Length { get; }

    /// <summary>The stems are at the level the model produced and in time with the track, so the track minus three of them is the
    /// fourth. False for a set separated before Sholto kept a manifest: its files may be too quiet, or late.</summary>
    public bool MatchTrack { get; init; } = true;

    /// <summary>Gives the buffers back. Idempotent: only the first call releases.</summary>
    public void Release()
    {
        if (Interlocked.Exchange(ref _released, 1) != 0) return;
        Drums.Release();
        Vocals.Release();
        Bass.Release();
        Other.Release();
    }
}
