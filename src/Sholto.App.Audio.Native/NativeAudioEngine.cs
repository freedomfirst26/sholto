using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Timing;
using Sholto.Data.Health;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;

namespace Sholto.App.Audio.Native;

/// <summary>
/// The open sound output of the native engine. It chooses the device, names the reasons and routes the master through
/// PipeWire as <see cref="AudioEngine"/> does; the difference is what is opened.
///
/// <para>Device calls can take long, so they run outside the session's gate, which the app thread takes every frame.
/// They share <c>_device</c> instead, and the engine is destroyed only while holding that too, so the handle they use
/// stays alive.</para>
/// </summary>
internal sealed class NativeAudioEngine : ILiveAudioEngine, INativeSessionMember
{
    private const int DefaultDeadlineDivisor = 1000;

    private readonly NativeEngineSession _session;
    private readonly IPipeWireRouter _pipeWireRouter;
    private readonly IControllerSoundCard _controllerCard;
    private readonly IDecodingEngine _decoding;
    private readonly AudioOutputOptions _output;
    private readonly AudioTimingOptions _timing;
    private readonly IAudioTimingReporter _timingReporter;
    private readonly IEventPublisher _events;
    private readonly AudioBackendLogLine _startedLine;
    private readonly ILog _log;
    private readonly Lock _device = new();
    private bool _running;
    private bool _masterCueActive;
    private HeadphoneMixGains? _headphoneMix;
    private string? _routedControllerNode;
    // What the engine had counted when the device started: the summary is of this device start.
    private ulong[] _durationBase = [];
    private ulong[] _gapBase = [];
    private long _overBase;
    private long _lateBase;

    public NativeAudioEngine(
        NativeEngineSession session,
        IReadOnlyList<NativeDeckPlayback> decks,
        IEnumerable<INeedsAudioEngine> engineDependents,
        IPipeWireRouter pipeWireRouter,
        IControllerSoundCard controllerCard,
        IDecodingEngine decoding,
        IOptions<AudioOutputOptions> output,
        IOptions<AudioTimingOptions> timing,
        IAudioTimingReporter timingReporter,
        IEventPublisher events,
        ILog log)
    {
        _session = session;
        _pipeWireRouter = pipeWireRouter;
        _controllerCard = controllerCard;
        _decoding = decoding;
        _output = output.Value;
        _timing = timing.Value;
        _timingReporter = timingReporter;
        _events = events;
        _log = log;
        _startedLine = new AudioBackendLogLine(new NativeBackendProbe());
        // Must come before the engine: libpulse reads PULSE_PROP when a context is created.
        if (!_pipeWireRouter.PrepareDirectChannelStream(_controllerCard))
            _log.Info("controller stream keeps PipeWire's default channel remix (no pw-link, or no controller)");
        _session.Create();
        _session.Join(this);
        _decoding.Attach(engineDependents);
        _log.Info($"native audio engine created; decks={decks.Count}");
        foreach (var deck in decks) deck.AnnounceEffects();
    }

    public bool IsRunning => _running;

    public MasterRoute Start(string? masterSpeakerName)
    {
        lock (_device)
        {
            if (_session.IsFaulted)
            {
                _log.Warn("native engine had stopped on a fault; starting a new one");
                _session.Restart();
            }
            // There is one already, unless replacing a faulted one failed last time.
            _session.Create();
            var engine = _session.Handle;

            var status = _session.Api.ListDevices(engine, out var devices);
            if (status != NativeMethods.SH_OK)
                throw Failed($"could not list sound cards ({status}): {_session.Api.LastError()}");

            var cards = devices.Where(d => _controllerCard.Matches(d.Name)).OrderBy(d => _controllerCard.Rank(d.Name)).ToList();
            bool haveController = cards.Count > 0;
            var target = haveController ? cards[0] : Resolve(devices, masterSpeakerName);

            ReadBaseline(engine);
            string? refused = null;
            status = Open(engine, target, out var channels);
            if (status == NativeMethods.SH_ERR_DEVICE && !target.IsDefault)
            {
                // The library never picks another card by itself; this side tries the default one.
                _log.Warn($"device '{target.Name}' could not be opened ({_session.Api.LastError()}); using default");
                refused = target.Name;
                haveController = false;
                target = Resolve(devices, null);
                status = Open(engine, target, out channels);
            }
            if (status != NativeMethods.SH_OK)
                throw Failed($"could not open '{target.Name}' ({status}): {_session.Api.LastError()}");

            _running = true;
            _timingReporter.Start(TimingSummary);
            _log.Info(_startedLine.DeviceStarted(target.Name, target.MaxChannels, channels, (uint)PeriodMs, (uint)Periods));
            if (haveController) MapControllerChannels();

            if (!haveController)
            {
                string why = refused is not null
                    ? $"'{refused}' could not be opened, so the default device"
                    : masterSpeakerName is null || masterSpeakerName == target.Name
                        ? "no controller connected"
                        : $"no controller connected and '{masterSpeakerName}' not found, so the default device";
                return new MasterRoute(target.Name, "opened directly: " + why);
            }
            if (masterSpeakerName is null)
                return new MasterRoute(target.Name, "on the controller: no separate speaker chosen");
            if (_controllerCard.Matches(masterSpeakerName))
                return new MasterRoute(target.Name, "on the controller: it was chosen");
            return ApplyPipeWireMasterRoute(target.Name, masterSpeakerName);
        }
    }

    public MasterRoute SwitchDevice(string masterSpeakerName)
    {
        lock (_device)
        {
            Stop();
            return Start(masterSpeakerName);
        }
    }

    public void Stop()
    {
        lock (_device)
        {
            // Undo any PipeWire master re-route before the device (and its ports) go away.
            if (_routedControllerNode is not null)
            {
                _pipeWireRouter.ResetMasterRoute(_routedControllerNode, _controllerCard);
                _routedControllerNode = null;
            }
            _timingReporter.Stop();
            var engine = _session.Handle;
            if (engine != 0)
            {
                var status = _session.Api.StopDevice(engine);
                if (status != NativeMethods.SH_OK)
                    _log.Warn($"native engine: stopping the device failed ({status}): {_session.Api.LastError()}");
            }
            _running = false;
        }
    }

    public void SetMasterCue(bool on)
    {
        lock (_session.Gate)
        {
            _masterCueActive = on;
            SendMasterCue();
        }
        _log.Info($"master cue {(on ? "ON" : "off")}");
    }

    public void SetHeadphoneMix(HeadphoneMixGains gains)
    {
        lock (_session.Gate)
        {
            _headphoneMix = gains;
            SendHeadphoneMix();
        }
    }

    public void Dispose()
    {
        lock (_device)
        {
            Stop();
            _session.Destroy();
            _decoding.Dispose();
        }
    }

    /// <summary>The callback timing since the device started, or null when there is none to give. The maxima are the
    /// engine's, which counts them from its creation.</summary>
    internal AudioTimingSummary? TimingSummary()
    {
        lock (_session.Gate)
        {
            var engine = _session.Handle;
            if (!_timing.Enabled || engine == 0) return null;
            var duration = new ulong[_timing.CallbackBucketCount + 1];
            var gaps = new ulong[_timing.GapBucketCount + 1];
            Span<double> max = stackalloc double[2];
            if (_session.Api.ReadTiming(engine, duration, gaps, max) != NativeMethods.SH_OK) return null;
            var state = _session.Api.ReadEngine(engine);
            return new AudioTimingSummary(
                new CallbackTimingSnapshot(_timing.BucketWidthMs, Since(duration, _durationBase),
                    Math.Max(0, state.OverDeadline - _overBase), max[0]),
                new CallbackTimingSnapshot(_timing.BucketWidthMs, Since(gaps, _gapBase),
                    Math.Max(0, state.Late - _lateBase), max[1]),
                state.DeadlineMicros / (double)DefaultDeadlineDivisor);
        }
    }

    void INativeSessionMember.Capture()
    {
    }

    void INativeSessionMember.Replay()
    {
        SendMasterCue();
        SendHeadphoneMix();
    }

    private int PeriodMs => Math.Max(1, _output.PeriodMs);

    private int Periods => Math.Max(2, _output.Periods);

    private int Open(nint engine, NativeDeviceInfo target, out int channels)
    {
        channels = target.MaxChannels >= 4 ? 4 : 2;
        return _session.Api.StartDevice(engine, target.Name, channels, PeriodMs, Periods);
    }

    private InvalidOperationException Failed(string why)
    {
        _events.Publish(new AudioEngineNotice("The sound card could not be opened. The log says why."));
        return new InvalidOperationException(why);
    }

    private NativeDeviceInfo Resolve(IReadOnlyList<NativeDeviceInfo> devices, string? deviceName)
    {
        if (deviceName is not null)
        {
            foreach (var device in devices)
                if (device.Name == deviceName) return device;
            _log.Warn($"device '{deviceName}' not found; using default");
        }
        foreach (var device in devices)
            if (device.IsDefault) return device;
        throw Failed("No playback devices found.");
    }

    private void MapControllerChannels()
    {
        var node = _pipeWireRouter.FindControllerSink(_controllerCard);
        if (node is null) { _log.Warn("channel map: controller sink not found via pactl"); return; }
        if (!_pipeWireRouter.MapStreamChannels(node, out var mapLog)) _log.Error($"channel map failed, cue may leak onto master: {mapLog}");
    }

    private MasterRoute ApplyPipeWireMasterRoute(string controllerName, string masterSpeakerName)
    {
        if (!_pipeWireRouter.IsAvailable())
            return StayedOnController(_pipeWireRouter.UnavailableReason);
        var controllerNode = _pipeWireRouter.FindControllerSink(_controllerCard);
        if (controllerNode is null)
            return StayedOnController("controller not found via pactl");
        var speaker = _pipeWireRouter.EnumerateSpeakerSinks(_controllerCard).FirstOrDefault(s => s.Desc == masterSpeakerName);
        if (speaker.Node is null)
            return StayedOnController($"'{masterSpeakerName}' not found among PipeWire sinks");
        if (!_pipeWireRouter.ApplyMasterRoute(controllerNode, speaker.Node, out var log))
            return StayedOnController($"route to '{masterSpeakerName}' failed: {log}");

        _routedControllerNode = controllerNode;
        return new MasterRoute(masterSpeakerName, $"routed to speakers: {log}");

        MasterRoute StayedOnController(string why) => new(controllerName, $"on the controller: {why}");
    }

    private void SendMasterCue()
    {
        if (_session.Handle != 0)
            _session.Check(_session.Api.SetMasterCue(_session.Handle, _masterCueActive, out _), "master cue");
    }

    private void SendHeadphoneMix()
    {
        if (_session.Handle != 0 && _headphoneMix is { } mix)
            _session.Check(_session.Api.SetHeadphoneMix(_session.Handle, true, mix.Cue, mix.Master, out _), "headphone mix");
    }

    private void ReadBaseline(nint engine)
    {
        lock (_session.Gate)
        {
            _durationBase = new ulong[_timing.CallbackBucketCount + 1];
            _gapBase = new ulong[_timing.GapBucketCount + 1];
            Span<double> max = stackalloc double[2];
            _overBase = _lateBase = 0;
            if (_session.Api.ReadTiming(engine, _durationBase, _gapBase, max) != NativeMethods.SH_OK) return;
            var state = _session.Api.ReadEngine(engine);
            _overBase = state.OverDeadline;
            _lateBase = state.Late;
        }
    }

    private long[] Since(ulong[] now, ulong[] baseline)
    {
        var counts = new long[now.Length];
        for (int i = 0; i < now.Length; i++)
            counts[i] = (long)(i < baseline.Length && now[i] >= baseline[i] ? now[i] - baseline[i] : now[i]);
        return counts;
    }
}
