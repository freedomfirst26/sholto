using Sholto.App.Analysis.Pooling;
using NAudio.Wave;
using NLayer.NAudioSupport;

namespace Sholto.App.Audio.Decoding;

/// <summary>MP3 via NLayer's fully-managed decoder. NAudio's own MP3 reader uses
/// MediaFoundation (mfplat.dll), which isn't present on Linux — NLayer sidesteps
/// that. Output is normalised through the shared NAudio resample tail.</summary>
public sealed class Mp3DecodeStrategy(INAudioDecoding decoding) : IAudioDecodeStrategy
{
    private readonly INAudioDecoding _decoding = decoding;

    public bool CanDecode(string extension) => extension == ".mp3";

    public float[] Decode(string filePath) =>
        _decoding.ReadNAudioToFloats(
            new Mp3FileReaderBase(filePath, fmt => new Mp3FrameDecompressor(fmt)));

    public PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool) =>
        _decoding.ReadNAudioInto(new Mp3FileReaderBase(filePath, fmt => new Mp3FrameDecompressor(fmt)), pool);
}
