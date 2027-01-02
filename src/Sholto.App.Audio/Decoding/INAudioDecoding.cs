using NAudio.Wave;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Decoding;

/// <summary>Shared NAudio tail for the MP3 and WAV/AIFF decode strategies: downmix,
/// resample to the target rate and read the whole stream into one float array.</summary>
public interface INAudioDecoding
{
    /// <summary>Reads <paramref name="waveStream"/> to interleaved stereo floats at the
    /// target sample rate. Takes ownership of (disposes) the stream.</summary>
    float[] ReadNAudioToFloats(WaveStream waveStream);

    /// <summary>Like <see cref="ReadNAudioToFloats"/>, into a buffer from <paramref name="pool"/>.</summary>
    PooledBuffer<float> ReadNAudioInto(WaveStream waveStream, IBufferPool<float> pool);

    /// <summary>Like <see cref="ReadNAudioInto(WaveStream, IBufferPool{float})"/>, calling <paramref name="onSamples"/> with the
    /// number of float samples written so far after each read block. The default cannot report progress and just calls the
    /// two-argument overload.</summary>
    PooledBuffer<float> ReadNAudioInto(WaveStream waveStream, IBufferPool<float> pool, Action<long>? onSamples) =>
        ReadNAudioInto(waveStream, pool);
}
