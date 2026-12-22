using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;

namespace Sholto.App.Audio;

/// <summary>
/// Decodes an audio file into interleaved float PCM at <see cref="AudioFileDecoder.TargetSampleRate"/> /
/// <see cref="AudioFileDecoder.TargetChannels"/>. Extracted so collaborators that only
/// need to decode a file (e.g. <see cref="Deck"/>) can take this instead of the
/// concrete <see cref="AudioFileDecoder"/> — a test harness can then substitute a fake
/// decoder without touching a file on disk.
/// </summary>
public interface IAudioFileDecoder
{
    float[] Decode(string filePath);

    /// <summary>Decodes into a buffer from <paramref name="pool"/>, so a load reuses the arrays of the track it replaced instead
    /// of allocating new ones. Returns the samples with the rate and channel count they were decoded at; the
    /// caller owns the one reference it gets back. A decoder that cannot decode into a pool
    /// decodes as usual and lets the pool adopt the result.</summary>
    AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
}
