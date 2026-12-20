using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>The real <see cref="PlaybackProviderFactory"/>, remembering the last provider of each kind it built so a
/// test can see what the deck pushed to it.</summary>
internal sealed class RecordingPlaybackProviderFactory : IPlaybackProviderFactory
{
    private readonly PlaybackProviderFactory _inner = new(Options.Create(new LoopOptions()));

    public ScratchDataProvider? LastScratch { get; private set; }
    public StemMixDataProvider? LastStems { get; private set; }

    public ScratchDataProvider Scratch(float[] stereoSamples, int sampleRate) =>
        LastScratch = _inner.Scratch(stereoSamples, sampleRate);

    public ScratchDataProvider Scratch(float[] stereoSamples, int length, int sampleRate) =>
        LastScratch = _inner.Scratch(stereoSamples, length, sampleRate);

    public StemMixDataProvider Stems(StemSamples stemSamples, int sampleRate) =>
        LastStems = _inner.Stems(stemSamples, sampleRate);
}
