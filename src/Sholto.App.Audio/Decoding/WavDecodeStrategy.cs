using Sholto.App.Analysis.Pooling;
using NAudio.Wave;

namespace Sholto.App.Audio.Decoding;

/// <summary>WAV and AIFF via NAudio's managed readers (WaveFileReader / AiffFileReader,
/// selected by <see cref="AudioFileReader"/> on extension) — both work on Linux without
/// MediaFoundation. Output is normalised through the shared NAudio resample tail.</summary>
public sealed class WavDecodeStrategy(INAudioDecoding decoding) : IAudioDecodeStrategy
{
    private readonly INAudioDecoding _decoding = decoding;

    public bool CanDecode(string extension) =>
        extension is ".wav" or ".aiff" or ".aif";

    public float[] Decode(string filePath) =>
        _decoding.ReadNAudioToFloats(new AudioFileReader(filePath));

    public PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool) =>
        _decoding.ReadNAudioInto(new AudioFileReader(filePath), pool);

    public PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool, Action<long>? onSamples) =>
        _decoding.ReadNAudioInto(new AudioFileReader(filePath), pool, onSamples);
}
