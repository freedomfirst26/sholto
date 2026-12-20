namespace Sholto.App.Analysis.Samples;

/// <summary>A decoded run of interleaved samples: the first <see cref="Length"/> entries of <see cref="Array"/>, which may be
/// longer (a pooled buffer sized to the largest track seen). Reference-counted: whoever is handed one owns one reference and
/// calls <see cref="Release"/> when done; anyone who keeps it past that (a background analysis run) calls <see cref="Retain"/>
/// first. The last release hands the array back to its pool for the next load, so loads stop allocating hundreds of MB that
/// the GC then has to collect (and pause the audio thread for). A buffer without a pool just lets the array go.</summary>
public sealed class SampleBuffer
{
    private readonly ISampleBufferPool? _pool;
    private int _references = 1;

    /// <summary>Wraps an exact array that belongs to no pool (tests, callers that decoded on their own).</summary>
    public SampleBuffer(float[] samples) : this(samples, samples.Length, null)
    {
    }

    /// <summary>The first <paramref name="length"/> samples of <paramref name="array"/>, returned to <paramref name="pool"/> on the
    /// last <see cref="Release"/>.</summary>
    public SampleBuffer(float[] array, int length, ISampleBufferPool? pool)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, array.Length);
        Array = array;
        Length = length;
        _pool = pool;
    }

    /// <summary>The backing array; only the first <see cref="Length"/> entries are this buffer's samples.</summary>
    public float[] Array { get; }

    /// <summary>How many samples (not frames) are valid.</summary>
    public int Length { get; private set; }

    /// <summary>The valid samples.</summary>
    public Span<float> Span => Array.AsSpan(0, Length);

    /// <summary>The valid samples, for holding across an <c>await</c>.</summary>
    public ReadOnlyMemory<float> Memory => Array.AsMemory(0, Length);

    /// <summary>True when the backing array has no slack, so <see cref="Array"/> can stand in for an exact array.</summary>
    public bool IsExact => Array.Length == Length;

    /// <summary>Sets how many samples are valid, once a decoder knows; never more than the array holds.</summary>
    public void SetLength(int length)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, Array.Length);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        Length = length;
    }

    /// <summary>The samples as an array of exactly <see cref="Length"/>: the backing array when it fits, otherwise a copy. For
    /// code that needs a plain <c>float[]</c> (analysers on a cache miss); the copy is that caller's own.</summary>
    public float[] ToExactArray() => IsExact ? Array : Span.ToArray();

    /// <summary>Takes one more reference.</summary>
    public void Retain() => Interlocked.Increment(ref _references);

    /// <summary>Gives one reference back; the last one returns the array to its pool.</summary>
    public void Release()
    {
        int left = Interlocked.Decrement(ref _references);
        if (left == 0) _pool?.Return(Array);
        else if (left < 0) throw new InvalidOperationException("sample buffer released more times than it was retained");
    }
}
