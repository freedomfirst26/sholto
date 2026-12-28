using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;

namespace Sholto.App.Audio.Native;

/// <summary><see cref="IAudioEngineFactory"/> for the native engine. The decks it is given are not used: the engine
/// knows its own, which <paramref name="decks"/> built.</summary>
internal sealed class NativeAudioEngineFactory(
    NativeEngineSession session,
    NativeDeckPlaybackFactory decks,
    IOptions<AudioOutputOptions> output,
    IOptions<AudioTimingOptions> timing,
    IAudioTimingReporter timingReporter,
    IEventPublisher events,
    ILog log) : INativeAudioEngineFactory
{
    private readonly NativeEngineSession _session = session;
    private readonly NativeDeckPlaybackFactory _decks = decks;
    private readonly IOptions<AudioOutputOptions> _output = output;
    private readonly IOptions<AudioTimingOptions> _timing = timing;
    private readonly IAudioTimingReporter _timingReporter = timingReporter;
    private readonly IEventPublisher _events = events;
    private readonly ILog _log = log;

    public ILiveAudioEngine Create(IEnumerable<INeedsAudioEngine> engineDependents, IPipeWireRouter pipeWireRouter,
        IControllerSoundCard controllerCard, params IDeckPlayback[] decks) =>
        new NativeAudioEngine(_session, _decks.Built, engineDependents, pipeWireRouter, controllerCard,
            new SoundFlowDecodingEngine(), _output, _timing, _timingReporter, _events, _log);
}
