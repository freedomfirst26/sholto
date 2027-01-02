using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Decoding;

/// <summary>A per-container decode strategy. Turns one audio file into interleaved
/// float PCM at <see cref="AudioFileDecoder.TargetSampleRate"/> /
/// <see cref="AudioFileDecoder.TargetChannels"/>. One implementation per format so
/// each uses the decoder that actually works on this platform.</summary>
public interface IAudioDecodeStrategy
{
    /// <summary>True if this strategy handles the given lowercase extension
    /// (including the dot, e.g. ".flac").</summary>
    bool CanDecode(string extension);

    /// <summary>Decode to 48 kHz stereo interleaved float PCM.</summary>
    float[] Decode(string filePath);

    /// <summary>Decodes into a pooled buffer; see <see cref="IAudioFileDecoder.DecodeInto"/>.</summary>
    PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool);

    /// <summary>Like <see cref="DecodeInto(string, IBufferPool{float})"/>, calling <paramref name="onSamples"/> with the number of
    /// float samples written so far after each read block. The default cannot report progress and just calls the two-argument overload.</summary>
    PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool, Action<long>? onSamples) =>
        DecodeInto(filePath, pool);
}
