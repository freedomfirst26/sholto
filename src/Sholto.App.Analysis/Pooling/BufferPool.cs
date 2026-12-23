using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Pooling;

/// <summary>Keeps released arrays and hands them out again, so a load reuses the arrays of the track it replaced instead
/// of allocating fresh ones. New arrays are never smaller than the largest seen, so the kept set converges on arrays that fit any
/// track in the set. Arrays past <see cref="BufferPoolOptions.MaxPooledLength"/> (one very long track) are handed out but never
/// kept, and do not count as the largest seen. Thread-safe; any thread but the audio thread.</summary>
public sealed class BufferPool<T> : IBufferPool<T>
{
    private readonly int _maxIdle;
    private readonly List<T[]> _idle = [];
    private readonly Lock _lock = new();
    private int _largest;

    public BufferPool(IOptions<BufferPoolOptions> options)
    {
        _maxIdle = Math.Max(0, options.Value.MaxIdleBuffers);
        MaxPooledLength = Math.Max(0, options.Value.MaxPooledLength);
    }

    /// <inheritdoc/>
    public int MaxPooledLength { get; }

    /// <summary>Arrays waiting to be reused.</summary>
    public int IdleCount
    {
        get { lock (_lock) return _idle.Count; }
    }

    /// <inheritdoc/>
    public PooledBuffer<T> Rent(int minLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minLength);
        int size;
        lock (_lock)
        {
            int best = -1;
            for (int i = 0; i < _idle.Count; i++)
            {
                if (_idle[i].Length >= minLength && (best < 0 || _idle[i].Length < _idle[best].Length)) best = i;
            }
            if (best >= 0)
            {
                var reused = _idle[best];
                _idle.RemoveAt(best);
                return new PooledBuffer<T>(reused, minLength, this);
            }
            size = Math.Max(minLength, _largest);
            if (size <= MaxPooledLength) _largest = size;
        }
        return new PooledBuffer<T>(GC.AllocateUninitializedArray<T>(size), minLength, this);
    }

    /// <inheritdoc/>
    public PooledBuffer<T> Adopt(T[] array)
    {
        if (array.Length <= MaxPooledLength)
        {
            lock (_lock) _largest = Math.Max(_largest, array.Length);
        }
        return new PooledBuffer<T>(array, array.Length, this);
    }

    /// <inheritdoc/>
    public void Return(T[] array)
    {
        if (array.Length > MaxPooledLength) return; // left to the GC
        lock (_lock)
        {
            _idle.Add(array);
            if (_idle.Count <= _maxIdle) return;
            int smallest = 0;
            for (int i = 1; i < _idle.Count; i++)
                if (_idle[i].Length < _idle[smallest].Length) smallest = i;
            _idle.RemoveAt(smallest);
        }
    }
}
