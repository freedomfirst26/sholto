namespace Sholto.App.Analysis.Pooling;

/// <summary>A run of <see cref="Length"/> elements in memory that may be longer (a pooled array sized to the largest track
/// seen). Reference-counted: whoever is handed one owns one reference and calls <see cref="Release"/> when done; anyone who
/// keeps it past that (a background analysis run) calls <see cref="Retain"/> first. The last release hands the array back to
/// its pool for the next load, so loads stop allocating hundreds of MB that the GC then has to collect (and pause the audio
/// thread for). A buffer without a pool just lets the array go.
/// <para>Deliberately not an <c>IMemoryOwner&lt;T&gt;</c>: references are counted and handed on, so a <c>using</c> at a site
/// that hands its reference on would release it twice.</para></summary>
public sealed class PooledBuffer<T>
{
    private readonly T[] _array;
    private readonly IBufferPool<T>? _pool;
    private int _references = 1;

    /// <summary>Wraps an exact array that belongs to no pool (tests, callers that decoded on their own).</summary>
    public PooledBuffer(T[] array)
    {
        ArgumentNullException.ThrowIfNull(array);
        _array = array;
        Length = array.Length;
    }

    /// <summary>The first <paramref name="length"/> elements of <paramref name="array"/>, returned to <paramref name="pool"/> on
    /// the last <see cref="Release"/>.</summary>
    public PooledBuffer(T[] array, int length, IBufferPool<T>? pool)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, array.Length);
        _array = array;
        Length = length;
        _pool = pool;
    }

    /// <summary>How many elements are valid.</summary>
    public int Length { get; private set; }

    /// <summary>How many elements the backing array holds; never less than <see cref="Length"/>.</summary>
    public int Capacity => _array.Length;

    /// <summary>The valid elements.</summary>
    public Span<T> Span => _array.AsSpan(0, Length);

    /// <summary>The valid elements, for holding across an <c>await</c>.</summary>
    public ReadOnlyMemory<T> Memory => _array.AsMemory(0, Length);

    /// <summary>The backing array together with how much of it is valid, for APIs that only take a <c>T[]</c> (NAudio, the
    /// playback providers). The array may be longer than the count.</summary>
    public ArraySegment<T> Segment => new(_array, 0, Length);

    /// <summary>Sets how many elements are valid, up to <see cref="Capacity"/>. Only for whoever fills the buffer, before
    /// handing it on.</summary>
    public void SetLength(int length)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, _array.Length);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        Length = length;
    }

    /// <summary>The elements as an array of exactly <see cref="Length"/>: the backing array when it fits, otherwise a copy. For
    /// code that needs a plain array (analysers on a cache miss); the copy is that caller's own.</summary>
    public T[] ToExactArray() => Capacity == Length ? _array : Span.ToArray();

    /// <summary>Takes one more reference.</summary>
    public void Retain() => Interlocked.Increment(ref _references);

    /// <summary>Gives one reference back; the last one returns the array to its pool.</summary>
    public void Release()
    {
        int left = Interlocked.Decrement(ref _references);
        if (left == 0) _pool?.Return(_array);
        else if (left < 0) throw new InvalidOperationException("buffer released more times than it was retained");
    }
}
