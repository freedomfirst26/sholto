using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.Timing;
using Sholto.App.Decks.Previews;
using Sholto.App.Decks.Readiness;
using Sholto.App.Library;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IDeckSession"/>. The app logic and state that used to live in the deck view
/// model, with the view-model-only parts (brushes, ring colour, display strings, property
/// notifications) left behind. Threading: everything runs on the app thread; analysis events arrive on
/// worker threads and are posted onto it through <see cref="IAppThread"/>.</summary>
public sealed class DeckSession : IDeckSession
{
    private readonly IDeckPorts _ports;
    private readonly IDeckGain _gain;
    private readonly IDeckStemMix _stemMix;
    private readonly IDeckChannel _channel;
    private readonly IDeckTuneEditor _tuneEditor;
    private readonly IDeckTempoControl _tempoControl;
    private readonly IDeckPlayPhase _playPhase;
    private readonly IDeckAnalysisEvents _analysisEvents;
    private readonly IAppThread _appThread;
    private readonly IEventPublisher _publisher;
    private readonly ILog _log;
    private readonly IDeckHeldEffects _heldEffects;
    private readonly IAudioCallbackStamp _callbackStamp;

    private readonly IDeckHolding _holding;
    // The load state last announced, so a move that does not change it (a second load over the first) is not announced again.
    private DeckLoadState _announcedLoadState = DeckLoadState.Idle;

    private bool _isScrubbing;
    private bool _isScratching;
    private double _magneticGlowSec = -1;

    public DeckSession(int index, IDeckPorts ports, IDeckGain gain, IDeckStemMix stemMix, IDeckChannel channel, IDeckTuneEditor tuneEditor, IDeckTempoControl tempoControl, IDeckPlayPhase playPhase, IDeckAnalysisEvents analysisEvents, IDeckHeldEffects heldEffects, IDeckHolding holding, IDeckPreview preview,
        IAppThread appThread, IEventPublisher publisher, ILog log, IAudioCallbackStamp callbackStamp)
    {
        _callbackStamp = callbackStamp;
        Index = index;
        _holding = holding;
        Preview = preview;
        _ports = ports;
        _gain = gain;
        _gain.Changed += Raise;
        _stemMix = stemMix;
        _stemMix.Changed += Raise;
        _channel = channel;
        _tuneEditor = tuneEditor;
        _tuneEditor.Changed += Raise;
        _tempoControl = tempoControl;
        _tempoControl.Changed += Raise;
        _tempoControl.BpmMultiplierChosen += OnBpmMultiplierChosen;
        _tempoControl.KeyLockChosen += OnKeyLockChosen;
        _playPhase = playPhase;
        _playPhase.Changed += Raise;
        _analysisEvents = analysisEvents;
        _analysisEvents.Changed += Raise;
        _heldEffects = heldEffects;
        _heldEffects.Changed += Raise;
        _appThread = appThread;
        _publisher = publisher;
        _log = log;

        _analysisEvents.Rebind();
        Looping.LoopChanged += OnLoopChanged;
        Beatgrid.GridNudgedChanged += OnGridNudgedChanged;
        Mixer.CueChanged += OnCueChanged;

        // Publish the full starting picture so a subscriber that joins later is replayed it.
        _playPhase.PublishCurrent();
        _stemMix.PublishCurrent();
        _channel.PublishCurrent();
        _heldEffects.PublishCurrent();
    }

    public int Index { get; }

    public event Action<DeckChange>? Changed;
    public event Action<DeckLoadState>? LoadStateChanged;
    public event Action<string, double>? BpmMultiplierChosen;
    public event Action<bool>? KeyLockChosen;
    public event Action? ScratchEnded;

    private void Raise(DeckChange change) => Changed?.Invoke(change);

    private void OnKeyLockChosen(bool on) => KeyLockChosen?.Invoke(on);

    private void OnBpmMultiplierChosen(double multiplier)
    {
        if (LoadedTrack is not null)
            BpmMultiplierChosen?.Invoke(LoadedTrack.FilePath, multiplier);
    }

    // ---- Ports: each is the matching role of the injected IDeckPorts ---------------------------
    public ITransportControl Transport => _ports.Transport;
    public IDeckLooping Looping => _ports.Looping;
    public IDeckBeatgrid Beatgrid => _ports.Beatgrid;
    public IDeckTempo Tempo => _ports.Tempo;
    public IDeckMixer Mixer => _ports.Mixer;
    public IDeckEffects Effects => _ports.Effects;
    public IStemControl Stems => _ports.Stems;
    public IDeckVocalEdits VocalEdits => _ports.VocalEdits;
    public ITrackLoading Loading => _ports.Loading;
    public IDeckScratch Scratch => _ports.Scratch;
    public IDeckPlayhead Playhead => _ports.Playhead;
    public IDeckReset Reset => _ports.Reset;
    public IEngineDeck Engine => _ports.Engine;

    // ---- Port events, marshalled onto the app thread -------------------------------------------
    private void OnLoopChanged(LoopRegion? _) => _appThread.Post(RaiseLoop);
    private void OnGridNudgedChanged(bool _) => _appThread.Post(RaiseGridNudged);
    private void OnCueChanged(bool _) => _appThread.Post(RaiseCue);

    private void RaiseLoop() => Raise(DeckChange.Loop);
    private void RaiseGridNudged() => Raise(DeckChange.GridNudged);
    private void RaiseCue() => Raise(DeckChange.Cue);

    // ---- Load ----------------------------------------------------------------------------------
    public DeckContents Contents => _holding.Contents;

    public IDeckPreview Preview { get; }

    public Track? LoadedTrack => _holding.Track;

    /// <summary>Lifecycle state of this deck's track: <see cref="Contents"/> as the interfaces see it.
    /// <see cref="LoadStateChanged"/> carries the typed transition for consumers that prefer one specific signal.</summary>
    public DeckLoadState LoadState => _holding.LoadState;

    private void AnnounceLoadState()
    {
        var state = LoadState;
        if (_announcedLoadState == state) return;
        _announcedLoadState = state;
        Raise(DeckChange.LoadState);
        LoadStateChanged?.Invoke(state);
    }

    public bool IsLoaded => Contents == DeckContents.Loaded;

    public TrackAnalysis Analysis => Loading.Analysis;

    /// <summary>True once the track has completed basic analysis (BPM + beat grid). Magnet-lock and other
    /// analysis-derived features gate on it.</summary>
    public bool HasAnalysis => Analysis.Basic is not null;

    /// <summary>True once Separated stems have landed for this track.</summary>
    public bool HasStems => Analysis.Get<StemPaths>() is not null;

    public Key? LoadedKey => Analysis.Get<KeyAnalysis>()?.Key?.Shifted(KeyShift);

    /// <summary>True when the deck is allowed to start playback. Gated on basic analysis being available:
    /// play is denied until the beat grid / BPM are known, because every downstream feature (magnet, sync,
    /// beat-jump, EffectiveBpm display) assumes that data exists.</summary>
    public bool CanPlay => IsLoaded && HasAnalysis;

    /// <summary>The load did not come off (decode error etc.). A track that was on the deck before is still in the player, perhaps
    /// still playing, so the deck becomes its again in every respect: title, cues, grid and file. With none the deck keeps the
    /// failed title and holds nothing else.</summary>
    public void LoadFailed()
    {
        _playPhase.Waiting = false;
        if (Contents == DeckContents.LoadingOverOld && Loading.CancelLoad())
        {
            double bpmMultiplier = _holding.GiveBack();
            _analysisEvents.Rebind();
            Raise(DeckChange.LoadedTrack);
            AnnounceLoadState();
            _tempoControl.RestoreMultiplier(bpmMultiplier);
            IsPlaying = Loading.IsPlaying;
            _analysisEvents.Refresh();
        }
        else
        {
            EndScratch(keepPlaying: false);
            Loading.Unload();
            _holding.Fail();
            _analysisEvents.Rebind();
            AnnounceLoadState();
            IsPlaying = false;
            PlayPosition = 0;
        }
        Raise(DeckChange.IsLoaded);
        Raise(DeckChange.AnalysisReset);
    }

    /// <summary>Update the deck for the incoming track immediately, before audio samples have been
    /// decoded. Clears stale analysis-derived state so the deck doesn't show the previous track's data under
    /// the new title for the 1-3 s decode wait. Audio for the previous track keeps playing until
    /// <see cref="LoadTrack"/> lands.</summary>
    public void BeginLoad(Track track, double bpmMultiplier = 1.0)
    {
        _holding.Begin(track, overOld: Loading.IsLoaded, _tempoControl.BpmMultiplier);
        _playPhase.Waiting = false;   // PLAY was pressed for a track that is no longer coming
        Preview.End();
        AnnounceLoadState();
        _tempoControl.ClearMagnet();  // fresh track, no magnet activity yet
        _tempoControl.ResetKeyShift(); // and in its own key
        // Reset every per-deck control so a new track starts with a clean signal path: no carryover from
        // what the previous track was doing (EQ kills, filter sweeps, attenuated stems, active loop, muted
        // pads). The audio side is wiped in Reset.ResetControls; the toggles + level state below are reset
        // in parallel so the published state matches.
        Reset.ResetControls();
        _stemMix.ResetForNewTrack();
        _channel.ResetForNewTrack();
        // ResetControls also switches every held effect off on the audio side; say so.
        _heldEffects.ResetForNewTrack();
        Loading.BeginLoad(track.FilePath);
        // Loading.Analysis was just replaced with a fresh instance; hook onto it so the new track's
        // analyses reach this session, not the previous track's stale subscription.
        _analysisEvents.Rebind();
        Raise(DeckChange.LoadedTrack);
        _tempoControl.RestoreMultiplier(bpmMultiplier);
        IsPlaying = false;
        PlayPosition = 0;
        SetMarkers([]);                 // clear the old track's markers
        _analysisEvents.ClearLayout();
        Raise(DeckChange.AnalysisReset);
    }

    /// <summary>Streaming load: hands the file path to the audio engine so audio starts in ~100 ms, no
    /// upfront MP3 decode. Analysis (BPM/key) still happens in the background and unlocks features as each
    /// event lands.</summary>
    public void LoadStreaming(Track track, string filePath, double bpmMultiplier = 1.0)
    {
        EndScratch(keepPlaying: false);
        Loading.LoadStreaming(filePath);
        Land(track, bpmMultiplier);
    }

    public void LoadTrack(Track track, string filePath, float[] samples, double bpmMultiplier = 1.0) =>
        LoadTrack(track, filePath,
            new AudioSamples(new PooledBuffer<float>(samples), AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels), bpmMultiplier);

    public void LoadTrack(Track track, string filePath, AudioSamples audio, double bpmMultiplier = 1.0)
    {
        // A brake or a hand still on the old track has nothing left to act on, and must not start the new one.
        EndScratch(keepPlaying: false);
        Loading.Load(filePath, audio);
        Land(track, bpmMultiplier);
    }

    /// <summary>The track is in the player: the deck is its. It starts at once when PLAY was pressed while it loaded.</summary>
    private void Land(Track track, double bpmMultiplier)
    {
        bool playNow = _playPhase.Waiting;
        _playPhase.Waiting = false;
        Preview.End();
        _channel.Reapply();
        // The load replaces TrackAnalysis again (in case the caller skipped BeginLoad). Resubscribe so
        // per-type events from the new instance reach the session.
        _analysisEvents.Rebind();
        _holding.Land(track);
        Raise(DeckChange.LoadedTrack);
        AnnounceLoadState();
        // Apply any persisted half / double override for this track. RestoreMultiplier does not raise
        // BpmMultiplierChosen: this came from disk, not the user.
        _tempoControl.RestoreMultiplier(bpmMultiplier);
        IsPlaying = false;
        PlayPosition = 0;
        Raise(DeckChange.IsLoaded);
        Raise(DeckChange.AnalysisReset);
        if (!playNow) return;
        Transport.Play();
        IsPlaying = Loading.IsPlaying;
    }

    public void Unload()
    {
        _playPhase.Waiting = false;
        Preview.End();
        EndScratch(keepPlaying: false);
        Loading.Unload();
        _holding.Clear();
        Raise(DeckChange.LoadedTrack);
        AnnounceLoadState();
        _tempoControl.ClearMagnet();
        _tempoControl.ResetKeyShift();
        IsPlaying = false;
        PlayPosition = 0;
        Raise(DeckChange.IsLoaded);
        Raise(DeckChange.AnalysisReset);
    }

    // ---- Transport -----------------------------------------------------------------------------
    public bool IsPlaying
    {
        get => _playPhase.IsPlaying;
        private set => _playPhase.IsPlaying = value;
    }

    public PlayPhase PlayState => _playPhase.PlayState;

    public bool EndFlashOn => _playPhase.EndFlashOn;

    public double PlayPosition
    {
        get => _playPhase.PlayPosition;
        set => _playPhase.PlayPosition = value;
    }

    public bool PlayWaiting => _playPhase.Waiting;

    public void TogglePlayWaiting()
    {
        if (Contents is DeckContents.Loading or DeckContents.LoadingOverOld) _playPhase.Waiting = !_playPhase.Waiting;
    }

    public double PlaybackSeconds => Playhead.PositionFrames / (double)AudioFileDecoder.TargetSampleRate;

    public void TogglePlay()
    {
        // Refuse to start playing until basic analysis (BPM + beat grid) is in. A silent ignore on the
        // first press is friendlier than a beep: the user usually presses again a moment later and it
        // works. Pause/resume is allowed freely once a track is actually playing.
        if (!Loading.IsPlaying && !CanPlay)
        {
            _log.Info($"play denied: analysis not ready (state={LoadState}, hasAnalysis={HasAnalysis})");
            return;
        }
        Transport.TogglePlay();
        IsPlaying = Loading.IsPlaying;
    }

    public void SyncPlayPosition()
    {
        // Transport state is owned by the audio Deck and can change without going through this session
        // (the play handler calls Transport.TogglePlay directly, the vinyl brake pauses from the scratch
        // engine, and a track simply ends). Follow the player here so PlayState / the BEAT SYNC LED / the
        // end-flash track reality. Skipped mid-scratch: the Deck force-starts a paused track while the
        // platter is held and restores the real state on release.
        if (!IsScratching) IsPlaying = Loading.IsPlaying;
        PublishAnchoredPosition();
        _playPhase.UpdateFlash();
    }

    public void SyncPlayWaiting() => _playPhase.UpdateFlash();

    public long AnchorTicks { get; private set; }

    public bool IsAdvancing => _hasAnchor && Loading.IsPlaying && !IsScrubbing && !IsScratching;

    private bool _hasAnchor;

    public double PlayRatePerSec { get; private set; }

    /// <summary>Reads the position together with the moment the audio callback made it true (seqlock: the stamp's sequence must be
    /// even and unchanged around the read; otherwise the last good anchor is kept and the position is not updated this tick), then
    /// sets the anchor fields before the position, so the frame the position change publishes carries them. Allocates nothing.</summary>
    private void PublishAnchoredPosition()
    {
        var stamp = _callbackStamp;
        long before = stamp.Sequence;
        long ticks = stamp.Ticks;
        double position = Playhead.PlayPosition;
        if ((before & 1) != 0 || before != stamp.Sequence) return;
        double trackSeconds = Playhead.TrackSeconds;
        AnchorTicks = ticks;
        PlayRatePerSec = trackSeconds > 0 ? Tempo.PlaybackSpeed / trackSeconds : 0;
        _hasAnchor = ticks != 0 && PlayRatePerSec > 0;
        PlayPosition = position;
    }

    // ---- Beat positions ------------------------------------------------------------------------
    public double NearestDownbeatSec() => NearestIn(Analysis.Basic?.DownbeatTimes);

    private double NearestIn(double[]? times)
    {
        if (times is null || times.Length == 0) return -1;
        double pos = PlaybackSeconds;
        int idx = Array.BinarySearch(times, pos);
        if (idx >= 0) return times[idx];
        idx = ~idx;
        if (idx >= times.Length) return times[^1];
        if (idx == 0) return times[0];
        return Math.Abs(times[idx] - pos) < Math.Abs(times[idx - 1] - pos)
            ? times[idx] : times[idx - 1];
    }

    // ---- Markers, segments ---------------------------------------------------------------------
    public double[] MarkerSecs { get; private set; } = [];

    public void SetMarkers(IReadOnlyList<double> secs)
    {
        MarkerSecs = secs is double[] a ? a : secs.ToArray();
        Raise(DeckChange.Markers);
    }


    public IReadOnlyList<SongSection> Sections => _analysisEvents.Layout.Sections;

    public PhraseGrid PhraseGrid => _analysisEvents.Layout.Phrases;

    public Beatgrid SectionGrid => _analysisEvents.Layout.Grid;

    // ---- BPM multiplier ------------------------------------------------------------------------
    public double SourceBpm => _tempoControl.SourceBpm;

    public double BpmMultiplier => _tempoControl.BpmMultiplier;

    public void ToggleBpmOverride() => _tempoControl.ToggleBpmOverride();
    public void HalveBpm() => _tempoControl.HalveBpm();
    public void DoubleBpm() => _tempoControl.DoubleBpm();
    public void ResetBpmMultiplier() => _tempoControl.ResetBpmMultiplier();

    /// <summary>Reset both tempo and grid back to the analysed detection: clears the BPM override + the
    /// half/double multiplier and the phase offset.</summary>
    public void ResetToAnalysis()
    {
        Beatgrid.ResetGrid();          // clears BPM override + phase offset (deletes row)
        _tempoControl.ResetBpmMultiplier();          // half/double back to unity
    }

    public double GridBpm => _tempoControl.GridBpm;

    public double EffectiveBpm => _tempoControl.EffectiveBpm;

    // ---- Tempo fader and range -----------------------------------------------------------------
    public bool IsTempoShifted => _tempoControl.IsTempoShifted;

    public bool WasMagnetAdjusted => _tempoControl.WasMagnetAdjusted;

    public bool MatchEffectiveBpm(double targetBpm) => _tempoControl.MatchEffectiveBpm(targetBpm);

    public bool SetEffectiveBpm(double bpm) => _tempoControl.SetEffectiveBpm(bpm);

    public double PhysicalTempoPosition => _tempoControl.PhysicalTempoPosition;

    public void SetTempoPosition(double pos) => _tempoControl.SetTempoPosition(pos);

    public void SetTempoRange(double range) => _tempoControl.SetTempoRange(range);

    public void CycleTempoRange() => _tempoControl.CycleTempoRange();

    // ---- Key lock ------------------------------------------------------------------------------
    public bool KeyLock => _tempoControl.KeyLock;

    public void SetKeyLock(bool on) => _tempoControl.SetKeyLock(on);

    public void ToggleKeyLock() => _tempoControl.ToggleKeyLock();

    public void RestoreKeyLock(bool on) => _tempoControl.RestoreKeyLock(on);

    public int KeyShift => _tempoControl.KeyShift;

    public void ShiftKey(int semitones) => _tempoControl.ShiftKey(semitones);

    public void ResetKeyShift() => _tempoControl.ResetKeyShift();

    // ---- Grid edit, tune editor ----------------------------------------------------------------
    public bool GridEditActive => _tuneEditor.GridEditActive;

    public void ToggleGridEdit() => _tuneEditor.ToggleGridEdit();

    public void OnGridClick(double seconds) => _tuneEditor.OnGridClick(seconds);

    public bool EditOpen => _tuneEditor.EditOpen;

    public void ToggleEdit() => _tuneEditor.ToggleEdit();
    public void OpenEdit() => _tuneEditor.OpenEdit();
    public void CloseEdit() => _tuneEditor.CloseEdit();

    // ---- EQ, filter, trim ----------------------------------------------------------------------
    public void SetEq(int band, double value) => _channel.SetEq(band, value);

    public void SetFilter(double position) => _channel.SetFilter(position);

    public void SetTrim(double position) => _channel.SetTrim(position);

    // ---- Stems ---------------------------------------------------------------------------------
    public bool VocalsActive
    {
        get => _stemMix.VocalsActive;
        set => _stemMix.VocalsActive = value;
    }

    public bool InstrumentalActive
    {
        get => _stemMix.InstrumentalActive;
        set => _stemMix.InstrumentalActive = value;
    }

    public bool DrumsActive
    {
        get => _stemMix.DrumsActive;
        set => _stemMix.DrumsActive = value;
    }

    public double DrumsLevel
    {
        get => _stemMix.DrumsLevel;
        set => _stemMix.DrumsLevel = value;
    }

    public double VocalsLevel
    {
        get => _stemMix.VocalsLevel;
        set => _stemMix.VocalsLevel = value;
    }

    public double InstrumentalLevel
    {
        get => _stemMix.InstrumentalLevel;
        set => _stemMix.InstrumentalLevel = value;
    }

    // ---- Performance flags ---------------------------------------------------------------------
    /// <summary>True while the user is actively turning the jog wheel on this deck. Drives the full-height
    /// guide line so the two decks' nearest downbeats can be eyeballed into alignment.</summary>
    public bool IsScrubbing
    {
        get => _isScrubbing;
        set
        {
            if (_isScrubbing == value) return;
            _isScrubbing = value;
            Raise(DeckChange.Scrubbing);
        }
    }

    public bool IsBraking { get; set; }

    public bool IsStopping { get; set; }

    public void EndScratch(bool keepPlaying)
    {
        if (!IsScratching) return;
        Scratch.EndScratch(keepPlaying);
        IsScratching = false;
        IsBraking = false;
        IsStopping = false;
        ScratchEnded?.Invoke();
        IsPlaying = Loading.IsPlaying;
    }

    /// <summary>True while a platter scratch is in flight on this deck (including the ~100 ms release decay
    /// back to rest); set by the scratch engine (<see cref="IsScrubbing"/> is the jog seek's). Gates
    /// magnetism/quantize so a beat-snap seek can't fire mid-scratch.</summary>
    public bool IsScratching
    {
        get => _isScratching;
        set
        {
            if (_isScratching == value) return;
            _isScratching = value;
            Raise(DeckChange.Scratching);
        }
    }

    /// <summary>Time of the beat that should glow green (magnetism active), or -1 = off.</summary>
    public double MagneticGlowSec
    {
        get => _magneticGlowSec;
        set
        {
            if (Math.Abs(_magneticGlowSec - value) < 0.001) return;
            _magneticGlowSec = value;
            Raise(DeckChange.MagneticGlow);
        }
    }

    // ---- Mixer, cue, echo ----------------------------------------------------------------------
    public double? ChannelGain
    {
        get => _gain.ChannelGain;
        set => _gain.ChannelGain = value;
    }

    public bool GainKnown => _gain.GainKnown;

    public double EffectiveGain => _gain.EffectiveGain;

    public bool IsMuted => _gain.IsMuted;

    public void SetCrossfadeGain(float gain) => _gain.SetCrossfadeGain(gain);

    public bool HeldForStart
    {
        get => _gain.HeldForStart;
        set => _gain.HeldForStart = value;
    }

    /// <summary>Headphone cue (PFL) membership: the deck is summed into the ch3-4 headphone mix at full
    /// level, pre-fader. The Deck is the source of truth: the setter flows to it, it raises CueChanged and
    /// we re-raise.</summary>
    public bool CueActive
    {
        get => Mixer.CueActive;
        set => Mixer.CueActive = value;
    }

    /// <summary>The deck's beat-repeat roll on/off state (the "roll" effect's enable parameter).</summary>
    public bool RollActive
    {
        get => _heldEffects.RollActive;
        set => _heldEffects.RollActive = value;
    }

    /// <summary>The deck's bitcrusher on/off state (the "crush" effect's enable parameter).</summary>
    public bool CrushActive
    {
        get => _heldEffects.CrushActive;
        set => _heldEffects.CrushActive = value;
    }

    /// <summary>The deck's trans (beat gate) on/off state (the "trans" effect's enable parameter).</summary>
    public bool TransActive
    {
        get => _heldEffects.TransActive;
        set => _heldEffects.TransActive = value;
    }

    public bool IsPadEffectActive(string effectId) => _heldEffects.IsPadEffectActive(effectId);

    public void SetPadEffectActive(string effectId, bool on) => _heldEffects.SetPadEffectActive(effectId, on);

    /// <summary>The deck's beat-synced echo on/off state.</summary>
    public bool EchoActive
    {
        get => _heldEffects.EchoActive;
        set => _heldEffects.EchoActive = value;
    }
}
