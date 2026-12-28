using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Playback;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Loading;

/// <summary>
/// Track load/unload, extracted out of <see cref="Deck"/>. Named for what it does — put a track on a deck
/// and take it off again — rather than "Deck…" like the earlier extractions,
/// following <c>TransportControl</c>'s naming rather than
/// <c>DeckLooping</c>/<c>DeckBeatgrid</c>/<c>DeckMixer</c>/<c>DeckTempo</c>'s.
///
/// <para><b>What this owns.</b> The loaded track's control-side state: the sample count, the current file path, what a
/// load in progress replaced, and the live <see cref="TrackAnalysis"/>. The sound (player, providers, buffers) is behind
/// <see cref="IDeckPlayback"/>.</para>
///
/// <para><b>What this writes back through instead of owning.</b> The
/// sibling components' internal-only reset hooks — <c>DeckBeatgrid.
/// ResetForNewTrack</c>/<c>SetDetectedBasic</c>, <c>DeckLooping.ExitLoop</c>
/// — and the tempo fader's current <c>PlaybackSpeed</c>, all handed in as narrow delegates
/// exactly like every other cross-component call in this codebase (no
/// back-reference to Deck or to a sibling's concrete type). The one piece of
/// state this writes back into <em>Deck itself</em> is the scratch flag: a
/// scratch mid-flight on the outgoing track has nothing left to drive once
/// <see cref="TearDownPlayers"/> runs, so it calls <c>resetScratching</c> —
/// the flag lives on <c>DeckScratch</c>; Deck routes the hook to its
/// <c>ResetForNewTrack</c>.</para>
///
/// <para><b>Ordering is load-bearing.</b> The loop is exited before the outgoing track is taken off the playback, and the
/// scratch flag is dropped after. Speed and Key lock are asked for right after a track goes on, and set on prepared stems
/// before they are handed over (the audio thread may take them up at once).</para>
///
/// <para><b>The echo/ResetControls bug.</b> A running echo used to survive a
/// track load and bleed the outgoing track's tail into the incoming one,
/// because <c>ResetControls</c> reset every other control but never flushed
/// the echo's delay line — fixed by adding <c>DeckMixer.ResetEcho</c> to it.
/// <c>ResetControls</c> is not part of this cluster (it stays on <c>Deck</c>,
/// calling <c>_loops.ExitLoop()</c>/<c>_mixer.ResetEcho()</c> directly) and
/// this class doesn't touch it — noted here only so nobody "simplifies" a
/// future load path by dropping that call.</para>
/// </summary>
internal sealed class TrackLoading : ITrackLoading
{
    private readonly IDeckPlayback _playback;
    private readonly ITrackAnalysisRun _analysisRun;

    // Narrow write-backs into sibling components' internal-only members and
    // into Deck's own scratch flag — see the class doc's "writes back
    // through" section. None of these is a back-reference to Deck or to a
    // sibling's concrete type.
    private readonly Action _resetForNewTrack;
    private readonly Func<BeatgridSnapshot> _gridSnapshot;
    private readonly Action<BeatgridSnapshot> _restoreGrid;
    private readonly Action _exitLoop;
    private readonly Func<float> _playbackSpeed;
    // Whether the audio should play key-locked: the deck's Key lock, off while a scratch is in flight.
    private readonly Func<bool> _keyLock;
    private readonly Action _resetScratching;
    private readonly ILog _log;

    public TrackLoading(
        IDeckPlayback playback,
        ITrackAnalysisRun analysisRun,
        Action resetForNewTrack,
        Func<BeatgridSnapshot> gridSnapshot,
        Action<BeatgridSnapshot> restoreGrid,
        Action exitLoop,
        Func<float> playbackSpeed,
        Func<bool> keyLock,
        Action resetScratching,
        ILog log)
    {
        _playback = playback;
        _analysisRun = analysisRun;
        _resetForNewTrack = resetForNewTrack;
        _gridSnapshot = gridSnapshot;
        _restoreGrid = restoreGrid;
        _exitLoop = exitLoop;
        _playbackSpeed = playbackSpeed;
        _keyLock = keyLock;
        _resetScratching = resetScratching;
        _log = log;

        // Relay analysis events exactly the way Deck relays this class's own
        // AnalysisUpdated (see Deck's constructor) — one hop further down the
        // same chain now that the analysis pipeline lives in its own class.
        _analysisRun.AnalysisUpdated += () => AnalysisUpdated?.Invoke();
    }

    /// <inheritdoc/>
    public IAnalysisProvider AnalysisProvider => _analysisRun.AnalysisProvider;
    /// <inheritdoc/>
    public IAnalysisReporter Reporter => _analysisRun.Reporter;
    /// <inheritdoc/>
    public TrackAnalysis Analysis => _analysisRun.Analysis;

    // The loaded track's samples, for CancelLoad to start its analysis again. The playback owns the reference.
    private AudioSamples? _track;
    private long _sampleCount;
    // Current track's file path — captured at Load / LoadStreaming so grid
    // adjustments can be persisted per-track via GridAdjustmentPut.
    private string? _currentFilePath;
    // What BeginLoad cleared about the track still in the player, kept until the new one lands (or is given up: CancelLoad).
    private ReplacedTrack? _replaced;

    /// <inheritdoc/>
    public event Action? AnalysisUpdated;

    /// <inheritdoc/>
    public bool IsLoaded => _playback.IsLoaded;
    /// <inheritdoc/>
    public bool IsPlaying => _playback.IsPlaying;

    // — Internal-only accessors. Not on ITrackLoading: these are the values
    // Deck's OTHER clusters read back. —

    internal long SampleCount => _sampleCount;
    internal string? CurrentFilePath => _currentFilePath;
    internal bool StemsLoaded => _playback.HasStems;

    /// <summary>Write-back target for <c>TrackAnalysisRun</c>'s <c>setSampleCount</c>
    /// delegate — the exact sample count lands here once
    /// the streaming path's decode finishes.</summary>
    internal void SetSampleCount(long count) => _sampleCount = count;

    /// <inheritdoc/>
    public void BeginLoad(string filePath)
    {
        // Only the first of several loads in a row clears a track that was really there.
        if (_playback.IsLoaded) _replaced ??= new ReplacedTrack(_analysisRun.TakeSnapshot(), _gridSnapshot());
        _analysisRun.Analysis = new TrackAnalysis();
        _analysisRun.Prestart(filePath);
        // Fresh track: drop the previous track's detection + adjustment so a
        // late-arriving regen can't apply the old offset to the new grid. The
        // new track's saved adjustment (if any) is re-applied by the load path
        // via ApplyGridAdjustment once its detection lands.
        _resetForNewTrack();
        AnalysisUpdated?.Invoke();
    }

    /// <inheritdoc/>
    public bool CancelLoad()
    {
        if (_replaced is not { } replaced || _currentFilePath is not { } path) return false;
        _replaced = null;
        if (StemsLoaded && replaced.Analysis.Analysis.Basic is not null)
        {
            _analysisRun.Restore(replaced.Analysis);
            _restoreGrid(replaced.Grid);
        }
        else
        {
            // Its analysis was still running when the load cut it off: start it again. What had finished comes from the caches.
            _analysisRun.Analysis = new TrackAnalysis();
            if (_track is { } audio) _analysisRun.KickOffAnalysis(path, audio);
            else _analysisRun.KickOffAnalysisFor(path);
        }
        _log.Info($"load given up: {Path.GetFileName(path)} is still on the deck");
        AnalysisUpdated?.Invoke();
        return true;
    }

    /// <inheritdoc/>
    public void LoadStreaming(string filePath)
    {
        if (!_playback.IsReady)
            throw new InvalidOperationException("AttachEngine must be called first.");
        if (_playback is not IStreamingDeckPlayback streaming)
            throw new NotSupportedException("This deck's audio cannot stream from disk.");

        _analysisRun.Analysis = new TrackAnalysis();

        TearDownPlayers();

        _sampleCount = streaming.LoadStreaming(filePath);
        // Only a file that had to be resampled into memory can change speed; the chunked stream ignores these.
        _playback.SetSpeed(_playbackSpeed());
        _playback.SetKeyLock(_keyLock());
        _currentFilePath = filePath;

        // BPM/key analysis for this track — see TrackAnalysisRun.KickOffAnalysisFor
        // for the decode-once-feed-both pipeline.
        _analysisRun.KickOffAnalysisFor(filePath);
    }

    /// <inheritdoc/>
    public void Load(string filePath, float[] stereoSamples, int sampleRate) =>
        Load(filePath, new AudioSamples(new PooledBuffer<float>(stereoSamples), sampleRate, AudioFileDecoder.TargetChannels));

    /// <summary>As <see cref="Load(string, float[], int)"/>, over decoded audio in a (pooled) buffer. The deck takes the caller's reference and
    /// releases it when the track comes off the deck.</summary>
    public void Load(string filePath, AudioSamples audio)
    {
        if (!_playback.IsReady)
        {
            audio.Samples.Release();
            throw new InvalidOperationException("AttachEngine must be called first.");
        }

        // BeginLoad already gave this track a fresh Analysis and pre-started its analysis; superseding
        // here would kill that work. Nothing has been applied to that Analysis yet.
        if (!_analysisRun.HasPrestartFor(filePath)) _analysisRun.Analysis = new TrackAnalysis();
        _sampleCount = audio.Frames;

        TearDownPlayers();
        _track = audio;
        _playback.LoadTrack(audio);
        _currentFilePath = filePath;
        _playback.SetSpeed(_playbackSpeed());
        _playback.SetKeyLock(_keyLock());

        // Analysis runs off-thread; deck plays immediately, beat grid appears when
        // ready. Basic and key run concurrently, THEN stems — deliberately sequenced
        // so stem worker doesn't compete with madmom/key for CPU while the beatgrid is
        // still pending. On stems completion, auto-switches this deck to stem-mix
        // playback (SwitchToStemMode below) via the onStemsReady callback.
        // See TrackAnalysisRun.KickOffAnalysis.
        _analysisRun.KickOffAnalysis(filePath, audio);
    }

    /// <summary>Take the track on the deck off it, with everything that must not carry over to the next one.</summary>
    private void TearDownPlayers()
    {
        // The track in the player goes, and its loop with it: nothing of it may carry over to the next one.
        _replaced = null;
        _exitLoop();
        _playback.Unload();
        _track = null;
        // A scratch mid-flight on the outgoing track has nothing left to drive —
        // drop the flag so a stale ScratchRate/EndScratch pair from the old
        // track can't act on the new one. The flag lives on
        // DeckScratch; Deck routes this hook to DeckScratch.ResetForNewTrack.
        _resetScratching();
    }

    /// <summary>Prepares the stem mix over <paramref name="stemSamples"/>. Heavy, so it runs off the app thread; hand
    /// the result to <see cref="SwitchToStemMode"/>.</summary>
    internal IPreparedStems BuildStemProvider(StemSamples stemSamples) => _playback.PrepareStems(stemSamples);

    /// <summary>Hands the deck over to <paramref name="prepared"/> (built off the app thread over
    /// <paramref name="stemSamples"/>) at the exact sample it had reached. The deck takes ownership of both.
    /// Internal (not private) so Deck can wire it in as <c>TrackAnalysisRun</c>'s <c>onStemsReady</c> callback — see
    /// <see cref="TrackAnalysisRun"/>'s class doc for why it stays here.</summary>
    internal void SwitchToStemMode(IPreparedStems prepared, StemSamples stemSamples)
    {
        // Before the handover: the audio thread may take the stems up at once.
        prepared.SetSpeed(_playbackSpeed());
        prepared.SetKeyLock(_keyLock());
        _playback.SwitchToStems(prepared, stemSamples);
    }

    /// <inheritdoc/>
    public void Unload()
    {
        TearDownPlayers();
        _sampleCount = 0;
        _currentFilePath = null;
        _analysisRun.Analysis = new TrackAnalysis();
        _resetForNewTrack();
        // Stem state lives with the stems; TearDownPlayers drops them,
        // so the next track loads with all stems audible by default.
        AnalysisUpdated?.Invoke();
    }
}
