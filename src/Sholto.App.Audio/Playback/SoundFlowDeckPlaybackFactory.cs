using Sholto.App.Audio.Decoding;
using Sholto.Data.Logging;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Playback;

/// <summary>Builds <see cref="SoundFlowDeckPlayback"/>s: today's engine.</summary>
public sealed class SoundFlowDeckPlaybackFactory(
    IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> effectFactories,
    IPlaybackProviderFactory providers,
    IAudioFileDecoder decoder,
    ILogFactory logs) : ISoundFlowDeckPlaybackFactory
{
    private readonly IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> _effectFactories = effectFactories;
    private readonly IPlaybackProviderFactory _providers = providers;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly ILogFactory _logs = logs;

    public IDeckPlayback Create(int deckIndex) =>
        new SoundFlowDeckPlayback(_effectFactories, _providers, _decoder, _logs.Create("Deck"));
}
