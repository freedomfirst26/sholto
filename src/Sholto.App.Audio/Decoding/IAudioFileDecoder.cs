using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Decks;

namespace Sholto.App.Audio.Decoding;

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
    /// of allocating new ones. Returns the samples with the rate and channel count they were
    /// decoded at; the caller owns the one reference it gets back. A decoder that cannot decode into a pool
    /// decodes as usual and lets the pool adopt the result (<see cref="IBufferPool{T}.Adopt"/>).</summary>
    AudioSamples DecodeInto(string filePath, IBufferPool<float> pool);

    /// <summary>Like <see cref="DecodeInto(string, IBufferPool{float})"/>, calling <paramref name="onSamples"/> with the number of
    /// float samples written so far after each read block. The default cannot report progress and just calls the two-argument overload.</summary>
    AudioSamples DecodeInto(string filePath, IBufferPool<float> pool, Action<long>? onSamples) =>
        DecodeInto(filePath, pool);
}
