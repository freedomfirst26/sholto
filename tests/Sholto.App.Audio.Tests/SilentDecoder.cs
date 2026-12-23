using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests;

/// <summary>An <see cref="IAudioFileDecoder"/> that returns a few silent frames.</summary>
internal sealed class SilentDecoder : IAudioFileDecoder
{
    public float[] Decode(string filePath) => new float[8];

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels);
}
