using Sholto.App.Analysis;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>The decode port of a deck with no analysis behind it: every decode fails, which the analysis a load starts
/// logs. A load itself is given decoded samples, so it never comes here.</summary>
public sealed class NoOpAudioFileDecoder : Sholto.App.Audio.Decoding.IAudioFileDecoder
{
    public float[] Decode(string filePath) =>
        throw new NotSupportedException("Sholto.Interface.Bench renders via Deck.LoadStreaming, which never decodes through this port.");

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(pool.Adopt(Decode(filePath)), Sholto.App.Audio.Decoding.AudioFileDecoder.TargetSampleRate, Sholto.App.Audio.Decoding.AudioFileDecoder.TargetChannels);
}
