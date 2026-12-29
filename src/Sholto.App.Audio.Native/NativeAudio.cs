using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Audio.Timing;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Audio.Native;

/// <summary>The sound engine's parts, for the composition root.</summary>
public sealed class NativeAudio
{
    // Among the core's handlers (0..99), ahead of them: released buffers go back to the pool before anything loads.
    private const int PumpOrder = 5;

    private readonly NativeEngineSession _session;
    private readonly NativeDeckPlaybackFactory _decks;
    private readonly ILog _log;

    internal NativeAudio(NativeEngineSession session, NativeDeckPlaybackFactory decks, IAudioOutputEnumerator outputs,
        ILog log)
    {
        Outputs = outputs;
        _session = session;
        _decks = decks;
        _log = log;
        var recorder = new NativeMixRecorder(session);
        session.Join(recorder);
        MixRecorder = recorder;
        RecordingRings = new NativeTapRingFactory(recorder);
        CallbackStamp = new NativeCallbackStamp(session);
    }

    public IDeckPlaybackFactory Decks => _decks;

    public IAudioOutputEnumerator Outputs { get; }

    public IMixRecorder MixRecorder { get; }

    public IStereoSampleRingFactory RecordingRings { get; }

    public IAudioCallbackStamp CallbackStamp { get; }

    /// <summary>The output's factory; also puts the event pump on <paramref name="frameClock"/>, so call it once.</summary>
    public IAudioEngineFactory CreateEngineFactory(
        IOptions<AudioOutputOptions> output,
        IOptions<AudioTimingOptions> timing,
        IAudioTimingReporter timingReporter,
        IOptions<AudioPriorityOptions> priority,
        IThreadScheduling scheduling,
        IRealtimeKit realtimeKit,
        IFrameClock frameClock,
        IAppThread appThread,
        IEventPublisher events)
    {
        var promoter = new NativeThreadPromoter(scheduling, realtimeKit, priority, _log);
        frameClock.Subscribe(new NativeEventPump(_session, _decks.Built, promoter, events, _log), PumpOrder);
        return new NativeAudioEngineFactory(_session, _decks, output, timing, timingReporter,
            new AppThreadEventPublisher(appThread, events), _log);
    }
}
