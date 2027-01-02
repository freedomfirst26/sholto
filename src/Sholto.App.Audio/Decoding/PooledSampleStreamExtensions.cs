using System.Runtime.InteropServices;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Decoding;

/// <summary>Reads a stream of raw 32-bit float samples into a pooled buffer.</summary>
internal static class PooledSampleStreamExtensions
{
    // The smallest step a pooled decode grows by: about ten seconds of 48 kHz stereo. Only matters before the pool holds a
    // track-sized array.
    private const int MinGrowFloats = 1 << 20;

    // Samples viewed as bytes per read. Guard: a view of a whole array throws past int.MaxValue bytes, which is 93 minutes of
    // 48 kHz stereo. Well above what a pipe hands over at once, so it costs no extra reads.
    private const int ReadBlockFloats = 1 << 16;

    /// <summary>Reads to the end of the stream. The buffer grows by half when full, stopping once at the longest array the pool
    /// keeps, so a track that fits the pool's limit always ends in an array that can be reused.</summary>
    public static PooledBuffer<float> ReadSamplesInto(this Stream samples, IBufferPool<float> pool, Action<long>? onSamples = null)
    {
        var buffer = pool.Rent(0);
        buffer.SetLength(buffer.Capacity); // the whole array is ours to fill until the real length is known
        try
        {
            int filled = 0;       // whole samples
            int partialBytes = 0; // bytes of the next sample already in place (a read can end inside one)
            while (true)
            {
                if (filled == buffer.Length)
                {
                    var bigger = pool.Rent(pool.GrownLength(buffer.Capacity));
                    bigger.SetLength(bigger.Capacity);
                    buffer.Span.CopyTo(bigger.Span);
                    buffer.Release();
                    buffer = bigger;
                }
                var block = buffer.Span.Slice(filled, Math.Min(ReadBlockFloats, buffer.Length - filled));
                int read = samples.Read(MemoryMarshal.AsBytes(block)[partialBytes..]);
                if (read == 0) break;
                partialBytes += read;
                filled += partialBytes / sizeof(float);
                partialBytes %= sizeof(float);
                onSamples?.Invoke(filled);
            }
            // A whole number of floats; a stray trailing byte or three is dropped, as Decode does.
            buffer.SetLength(filled);
            return buffer;
        }
        catch
        {
            buffer.Release();
            throw;
        }
    }

    private static int GrownLength(this IBufferPool<float> pool, int capacity)
    {
        if (capacity == Array.MaxLength)
            throw new InvalidOperationException("the track is too long to hold in memory");
        long grown = Math.Max(capacity + capacity / 2L, MinGrowFloats);
        if (capacity < pool.MaxPooledLength) grown = Math.Min(grown, pool.MaxPooledLength);
        return (int)Math.Min(grown, Array.MaxLength);
    }
}
