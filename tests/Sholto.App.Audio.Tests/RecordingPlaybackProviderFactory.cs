using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests;

/// <summary>The real <see cref="PlaybackProviderFactory"/>, remembering the last provider of each kind it built so a
/// test can see what the deck pushed to it.</summary>
internal sealed class RecordingPlaybackProviderFactory : IPlaybackProviderFactory
{
    private readonly PlaybackProviderFactory _inner = new PlaybackProviderFactoryBuilder().Build();

    public ScratchDataProvider? LastScratch { get; private set; }
    public StemMixDataProvider? LastStems { get; private set; }

    public ScratchDataProvider CreateScratch(float[] stereoSamples, int sampleRate) =>
        LastScratch = _inner.CreateScratch(stereoSamples, sampleRate);

    public ScratchDataProvider CreateScratch(AudioSamples audio) =>
        LastScratch = _inner.CreateScratch(audio);

    public StemMixDataProvider CreateStems(StemSamples stemSamples, int sampleRate) =>
        LastStems = _inner.CreateStems(stemSamples, sampleRate);
}
