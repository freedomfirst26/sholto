using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;

namespace Sholto.App;

/// <summary>Constructs the <see cref="AudioEngine"/> over SoundFlow deck playbacks; the arguments are passed through,
/// plus the deck format, the cue-router factory and the mix recording's master tap it was composed with, the device
/// buffer options and the callback timing reporter.</summary>
public sealed class AudioEngineFactory(
    ICueOutputRouterFactory cueRouterFactory,
    ILogFactory logs,
    IMasterTap masterTap,
    IOptions<AudioOutputOptions> output,
    IAudioTimingReporter timingReporter,
    SoundFlowDeckFormat deckFormat) : IAudioEngineFactory
{
    private readonly ICueOutputRouterFactory _cueRouterFactory = cueRouterFactory;
    private readonly ILogFactory _logs = logs;
    private readonly IMasterTap _masterTap = masterTap;
    private readonly IOptions<AudioOutputOptions> _output = output;
    private readonly IAudioTimingReporter _timingReporter = timingReporter;
    private readonly SoundFlowDeckFormat _deckFormat = deckFormat;

    public ILiveAudioEngine Create(IEnumerable<INeedsAudioEngine> engineDependents, IPipeWireRouter pipeWireRouter,
        IControllerSoundCard controllerCard, params IDeckPlayback[] decks) =>
        new AudioEngine(engineDependents, pipeWireRouter, controllerCard, _cueRouterFactory, _masterTap, _deckFormat.Value, _output,
            _timingReporter, _logs.Create("AudioEngine"), [.. decks.Select(d => d.EngineDeck())]);
}
