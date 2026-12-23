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

    /// <summary>Whether the samples are at the level the model produced them at, and so can be compared with the track. False for a
    /// set from before the stem files kept their divisors.</summary>
    public bool AtTrueLevel { get; init; } = true;

    /// <summary>Samples (not frames) of stem audio in each buffer: the shortest stem.</summary>
    public int Length { get; }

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
