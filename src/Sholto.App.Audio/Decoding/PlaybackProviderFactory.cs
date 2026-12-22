using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Decoding;

/// <summary>Default <see cref="IPlaybackProviderFactory"/>. Called on track load,
/// never from an audio callback. Each provider it builds gets its own Key lock
/// stretcher from the injected <see cref="IKeyLockStretcherFactory"/>, and its own
/// vinyl-speed reader over the one <see cref="SincKernel"/> this factory tabulates.</summary>
public sealed class PlaybackProviderFactory : IPlaybackProviderFactory
{
    private readonly IOptions<LoopOptions> _loopOptions;
    private readonly IOptions<VarispeedOptions> _varispeedOptions;
    private readonly IKeyLockStretcherFactory _stretchers;
    private readonly IOptions<KeyLockOptions> _keyLockOptions;
    private readonly SincKernel _kernel;

    public PlaybackProviderFactory(IOptions<LoopOptions> loopOptions, IOptions<VarispeedOptions> varispeedOptions,
        IKeyLockStretcherFactory stretchers, IOptions<KeyLockOptions> keyLockOptions)
    {
        _loopOptions = loopOptions;
        _varispeedOptions = varispeedOptions;
        _stretchers = stretchers;
        _keyLockOptions = keyLockOptions;
        _kernel = new SincKernel(varispeedOptions);
    }

    public ScratchDataProvider CreateScratch(float[] stereoSamples, int sampleRate) =>
        CreateScratch(stereoSamples, stereoSamples.Length, sampleRate);

    public ScratchDataProvider CreateScratch(AudioSamples audio)
    {
        var samples = audio.Samples.Segment;
        return CreateScratch(samples.Array!, samples.Count, audio.SampleRate);
    }

    private ScratchDataProvider CreateScratch(float[] stereoSamples, int length, int sampleRate) =>
        new(stereoSamples, length, sampleRate, _varispeedOptions, _stretchers.Create(), _keyLockOptions, Reader());

    public StemMixDataProvider CreateStems(StemSamples stemSamples, int sampleRate) =>
        new(stemSamples, sampleRate, _loopOptions, _varispeedOptions, _stretchers.Create(), _keyLockOptions, Reader());

    private PolyphaseSincReader Reader() => new(_kernel, _varispeedOptions);
}
