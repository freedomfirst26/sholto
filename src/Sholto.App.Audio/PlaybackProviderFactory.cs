using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio;

/// <summary>Default <see cref="IPlaybackProviderFactory"/>. Called on track load,
/// never from an audio callback. Each provider it builds gets its own Key lock
/// stretcher from the injected <see cref="IKeyLockStretcherFactory"/>.</summary>
public sealed class PlaybackProviderFactory : IPlaybackProviderFactory
{
    private readonly IOptions<LoopOptions> _loopOptions;
    private readonly IOptions<VarispeedOptions> _varispeedOptions;
    private readonly IKeyLockStretcherFactory _stretchers;
    private readonly IOptions<KeyLockOptions> _keyLockOptions;

    /// <summary>Factory whose providers read at the default <see cref="VarispeedOptions"/>.</summary>
    public PlaybackProviderFactory(IOptions<LoopOptions> loopOptions)
        : this(loopOptions, Options.Create(new VarispeedOptions()))
    {
    }

    /// <summary>Factory whose providers stretch at the default <see cref="KeyLockOptions"/>.</summary>
    public PlaybackProviderFactory(IOptions<LoopOptions> loopOptions, IOptions<VarispeedOptions> varispeedOptions)
        : this(loopOptions, varispeedOptions, Options.Create(new KeyLockOptions()))
    {
    }

    private PlaybackProviderFactory(IOptions<LoopOptions> loopOptions, IOptions<VarispeedOptions> varispeedOptions,
        IOptions<KeyLockOptions> keyLockOptions)
        : this(loopOptions, varispeedOptions, new KeyLockStretcherFactory(keyLockOptions), keyLockOptions)
    {
    }

    public PlaybackProviderFactory(IOptions<LoopOptions> loopOptions, IOptions<VarispeedOptions> varispeedOptions,
        IKeyLockStretcherFactory stretchers, IOptions<KeyLockOptions> keyLockOptions)
    {
        _loopOptions = loopOptions;
        _varispeedOptions = varispeedOptions;
        _stretchers = stretchers;
        _keyLockOptions = keyLockOptions;
    }

    public ScratchDataProvider Scratch(float[] stereoSamples, int sampleRate) =>
        new(stereoSamples, sampleRate, _varispeedOptions, _stretchers.Create(), _keyLockOptions);

    public StemMixDataProvider Stems(StemSamples stemSamples, int sampleRate) =>
        new(stemSamples, sampleRate, _loopOptions, _varispeedOptions, _stretchers.Create(), _keyLockOptions);
}
