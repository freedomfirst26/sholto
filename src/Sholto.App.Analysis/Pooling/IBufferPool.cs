namespace Sholto.App.Analysis.Pooling;

/// <summary>Large arrays kept for reuse across track and stem loads. Never touched by the audio thread: buffers are
/// rented and grown by decoders on worker threads, and come back when the deck that played them lets them go.</summary>
public interface IBufferPool<T>
{
    /// <summary>A buffer of at least <paramref name="minLength"/> elements, <see cref="PooledBuffer{T}.Length"/> set to it; reuses
    /// a kept array when one is big enough, otherwise allocates one at least as big as the largest seen.</summary>
    PooledBuffer<T> Rent(int minLength);

    /// <summary>Wraps an array decoded elsewhere, so that it too is kept for reuse when released.</summary>
    PooledBuffer<T> Adopt(T[] array);

    /// <summary>Takes an array back (called by <see cref="PooledBuffer{T}.Release"/>).</summary>
    void Return(T[] array);
}
