namespace Sholto.App.Analysis.Samples;

/// <summary>Large sample arrays kept for reuse across track and stem loads. Never touched by the audio thread: buffers are
/// rented and grown by decoders on worker threads, and come back when the deck that played them lets them go.</summary>
public interface ISampleBufferPool
{
    /// <summary>A buffer of at least <paramref name="minLength"/> samples, <see cref="SampleBuffer.Length"/> set to it; reuses a
    /// kept array when one is big enough, otherwise allocates one at least as big as the largest seen.</summary>
    SampleBuffer Rent(int minLength);

    /// <summary>Wraps an array decoded elsewhere, so that it too is kept for reuse when released.</summary>
    SampleBuffer Adopt(float[] samples);

    /// <summary>Takes an array back (called by <see cref="SampleBuffer.Release"/>).</summary>
    void Return(float[] array);
}
