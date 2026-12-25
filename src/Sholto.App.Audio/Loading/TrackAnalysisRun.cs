using Sholto.App.Audio.Playback;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Stems;
using Sholto.Data.Logging;
using Sholto.Data.Stems;
using Sholto.Data.Timing;
using Sholto.Data.VocalClash;
using System.ComponentModel;

namespace Sholto.App.Audio.Loading;

/// <summary>
/// BPM/key/stem analysis orchestration for the track currently on a deck,
/// extracted out of <see cref="TrackLoading"/> (see that class's header for
/// the full history of the Deck extraction programme).
///
/// <para><b>What stayed behind and why.</b> <see cref="TrackLoading.SwitchToStemMode"/>
/// does NOT move here even though it's triggered by this class's stem analysis
/// landing: it's the one point in this cluster that touches the live audio
/// graph (rebuilds the <c>SoundPlayer</c>, interacts with the held scratch
/// provider) and stays with the rest of that state on <c>TrackLoading</c>.
/// This class calls it back through the narrow <c>onStemsReady</c> delegate,
/// at the exact point in the sequence <c>TrackLoading.Load</c> used to call it
/// directly — after the stem paths and vocal regions are on <c>Analysis</c>, after
/// <c>AnalysisUpdated</c> — so stem-mix switchover is neither reordered nor duplicated.
/// The stem stage (<see cref="IAnalysisStage{TResult}"/> of <see cref="StemAnalysis"/>)
/// runs end to end: separation, decode, vocal regions. It hands the decoded
/// <see cref="StemSamples"/> (~370 MB) straight to <c>onStemsReady</c>; the
/// <see cref="StemAnalysis"/> itself is never stored on <c>Analysis</c>, which
/// would pin those buffers for the life of the track.</para>
///
/// <para><b>Threading and supersession.</b> The compute runs on the thread pool;
/// every result is applied on the app thread through <see cref="IAppThread"/>.
/// Each run is tied to the load generation that started it: assigning
/// <see cref="Analysis"/> (which <see cref="TrackLoading"/> does on every load,
/// begin-load and unload) bumps the generation and cancels the run in flight, so
/// its madmom/stem worker process is killed at the ExternalTools boundary, and a result
/// that still arrives is dropped on the app thread because its generation is no
/// longer current.</para>
///
/// <para><b>Write-backs.</b> <c>setDetectedBasic</c> and <c>setSampleCount</c>
/// are narrow delegates onto state <c>TrackLoading</c>/<c>DeckBeatgrid</c> own
/// (see their own docs) — same pattern as every other cross-component call in
/// this codebase, no back-reference to a concrete sibling type.</para>
/// </summary>
internal sealed class TrackAnalysisRun(
    IAnalysisProvider analysisProvider,
    IKeyAnalysisStore keyStore,
    IKeyAnalyzer keyAnalyzer,
    IVocalRegionEditStore vocalEdits,
    IVocalRegionsFactory vocalRegionsFactory,
    IStemStage stems,
    IAnalysisReporter reporter,
    IStemsStatusFactory stemsStatus,
    IAudioFileDecoder decoder,
    IAppThread appThread,
    Action<BasicAnalysis> setDetectedBasic,
    Action<long> setSampleCount,
    Func<StemSamples, IPreparedStems> buildStemProvider,
    Action<IPreparedStems, StemSamples> onStemsReady,
    IStemMixtureBalancer stemMixture,
    ILog log) : ITrackAnalysisRun
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly IKeyAnalyzer _keyAnalyzer = keyAnalyzer;
    private readonly IVocalRegionEditStore _vocalEdits = vocalEdits;
    private readonly IVocalRegionsFactory _vocalRegionsFactory = vocalRegionsFactory;

    // The vocal bars the detector found for the track on the deck, and its path, for re-applying the DJ's edits. App thread only.
    private IReadOnlyList<VocalRegion> _detectedVocals = [];
    private string? _vocalsPath;
    private readonly IStemStage _stems = stems;
    private readonly IStemsStatusFactory _stemsStatus = stemsStatus;

    // The stem run this deck is following for the status chip. _stemsPath and _stemsGeneration are read from the
    // reporter's thread; everything else here is app thread only.
    private volatile string? _stemsPath;
    private volatile int _stemsGeneration;
    private AnalysisStepStatus? _watchedStep;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = log;

    // App thread only. _generation names the load the current run belongs to;
    // _cts is that run's cancellation, cancelled when the next load supersedes it.
    private int _generation;
    private CancellationTokenSource _cts = new();
    private TrackAnalysis _analysis = new();
    private PrestartedAnalysis? _prestart;

    private readonly Action<BasicAnalysis> _setDetectedBasic = setDetectedBasic;
    private readonly Action<long> _setSampleCount = setSampleCount;
    private readonly Func<StemSamples, IPreparedStems> _buildStemProvider = buildStemProvider;
    private readonly Action<IPreparedStems, StemSamples> _onStemsReady = onStemsReady;
    private readonly IStemMixtureBalancer _stemMixture = stemMixture;

    /// <inheritdoc/>
    public IAnalysisProvider AnalysisProvider { get; } = analysisProvider;
    /// <inheritdoc/>
    public IAnalysisReporter Reporter { get; } = reporter;
    /// <inheritdoc/>
    public TrackAnalysis Analysis
    {
        get => _analysis;
        set
        {
            _analysis = value;
            Supersede();
        }
    }

    /// <inheritdoc/>
    public event Action? AnalysisUpdated;

    public void Prestart(string filePath)
    {
        BeginStemsStatus(filePath);
        var ct = _cts.Token;
        _prestart = new PrestartedAnalysis(
            _generation,
            filePath,
            BeginBasic(filePath, ct),
            Task.Run(() => StartStemsIfOverlapAsync(filePath, ct)));
    }

    /// <inheritdoc/>
    public bool HasPrestartFor(string filePath) =>
        _prestart is { } p && p.Generation == _generation && p.FilePath == filePath;

    private Task<IBasicAnalysisRequest> BeginBasic(string filePath, CancellationToken ct) =>
        Task.Run(() => AnalysisProvider.Begin(filePath, ct));

    /// <inheritdoc/>
    public AnalysisSnapshot TakeSnapshot() => new(_analysis, _detectedVocals, _vocalsPath);

    /// <inheritdoc/>
    public void Restore(AnalysisSnapshot before)
    {
        Analysis = before.Analysis;
        _detectedVocals = before.DetectedVocals;
        _vocalsPath = before.VocalsPath;
    }

    /// <summary>Starts the stem run now if stems may overlap basic analysis; null means they follow basic.</summary>
    private async Task<Task<StemAnalysis>?> StartStemsIfOverlapAsync(string filePath, CancellationToken ct)
    {
        if (!await CanOverlapAsync(ct)) return null;
        return _stems.RunAsync(filePath, AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels, ct);
    }

    /// <inheritdoc/>
    public void KickOffAnalysisFor(string filePath)
    {
        var generation = _generation;
        var ct = _cts.Token;
        _ = Task.Run(async () =>
        {
            float[]? samples = null;
            try
            {
                // Decode once for both basic and key analysis. After both finish
                // we drop the reference so the ~92 MB float[] can be GC'd.
                samples = _decoder.Decode(filePath);
                ct.ThrowIfCancellationRequested();
                int sampleRate = AudioFileDecoder.TargetSampleRate;

                // Update the visible sample count now that we have the exact value.
                long frames = samples.Length / 2;
                Apply(generation, () => _setSampleCount(frames));

                var track = new DecodedTrack(filePath, samples, sampleRate, AudioFileDecoder.TargetChannels);
                await RunBasicPhaseAsync(track, BeginBasic(filePath, ct), generation, ct);
            }
            catch (Exception ex)
            {
                // Cancelled runs (a newer load superseded this one) end however they end; stay silent.
                if (!ct.IsCancellationRequested)
                {
                    _log.Error($"background analysis failed: {ex.Message}");
                }
            }
            finally
            {
                // Drop our reference to the decoded buffer. The GetAsync / KeyAnalyzer
                // calls have already consumed what they need; nothing else holds it.
                samples = null;
            }
        });
    }

    /// <inheritdoc/>
    public void KickOffAnalysis(string filePath, AudioSamples audio)
    {
        // The run keeps its own reference for as long as it can read the samples (the stems are balanced against them
        // minutes later), so the deck unloading the track cannot hand the buffer to the next decode under it.
        audio.Samples.Retain();
        // Analysers that must compute (a cache miss) get their own exact copy, made the first time one asks; a load whose
        // analysis is all cached never copies the deck's buffer.
        var track = new DecodedTrack(filePath, audio);
        KickOffAnalysis(track, MixtureOf(audio), done: audio.Samples.Release);
    }

    private void KickOffAnalysis(DecodedTrack track, ReadOnlyMemory<float>? mixture, Action done)
    {
        BeginStemsStatus(track.FilePath);
        var generation = _generation;
        var ct = _cts.Token;
        var adopted = HasPrestartFor(track.FilePath) ? _prestart : null;
        _prestart = null;
        _ = Task.Run(async () =>
        {
            try
            {
                var basicTask = RunBasicPhaseAsync(track, adopted?.Basic ?? BeginBasic(track.FilePath, ct), generation, ct);

                // A prestart that found stems may overlap has already started them.
                var early = adopted is null ? null : await adopted.Stems;
                if (early is not null)
                {
                    await Task.WhenAll(basicTask, ApplyStemsAsync(early, track.FilePath, mixture, generation, ct));
                    return;
                }

                // Stems have NO data dependency on Basic: stem worker opens the file itself. Whether
                // they may overlap it is a CPU-scheduling question. stem worker on the CPU saturates
                // every core for 30-180 s and would starve madmom while the user waits for a
                // beatgrid, so it stays serial. On CUDA (confirmed once by the stage, 8 s for a
                // 60 s clip, ~10 s of CPU) there is nothing to protect, so it starts now.
                if (await CanOverlapAsync(ct))
                {
                    await Task.WhenAll(basicTask, RunAdvancedPhaseAsync(track, mixture, generation, ct));
                    return;
                }

                await basicTask;
                if (ct.IsCancellationRequested) return;
                await RunAdvancedPhaseAsync(track, mixture, generation, ct);
            }
            finally
            {
                done();
            }
        });
    }

    /// <summary>Whether stems may start alongside basic analysis. Any failure to find out means no.</summary>
    private async Task<bool> CanOverlapAsync(CancellationToken ct)
    {
        try { return _stems.IsAvailable && await _stems.CanOverlapBasicAnalysisAsync(ct); }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested) _log.Error($"stem device probe failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>A new load (or an unload) makes every run in flight stale: bump the
    /// generation so applied results are dropped, and cancel so the processes die.</summary>
    private void Supersede()
    {
        StopFollowingStems();
        _prestart = null;
        _detectedVocals = [];
        _vocalsPath = null;
        _generation++;
        var superseded = _cts;
        _cts = new CancellationTokenSource();
        superseded.Cancel();
    }

    /// <summary>Starts following this track's stem run: queued now (on the CPU the run waits behind basic analysis),
    /// then the reporter's stems step drives separating / loading. Idempotent for the same path, so adopting a prestart
    /// does not reset a run already under way. App thread.</summary>
    private void BeginStemsStatus(string filePath)
    {
        if (_stemsPath == filePath) return;
        StopFollowingStems();
        _stemsPath = filePath;
        _stemsGeneration = _generation;
        if (!_stems.IsAvailableFor(filePath))
        {
            PublishStems(new StemsStatus(StemsState.NotInstalled));
            return;
        }

        _watchedStep = Reporter.ReportFor(filePath).GetOrCreate(AnalysisSteps.Stems);
        _watchedStep.PropertyChanged += OnStemsStepChanged;
        PublishStems(new StemsStatus(StemsState.Queued));
        // Busy on the track-list row from the load, not only once the stage starts.
        Reporter.Running(filePath, AnalysisSteps.Stems, 0, AnalysisSteps.StemsWaitingMessage);
    }

    /// <summary>A superseded run stops driving the chip, and a step it left waiting or running goes back to idle.</summary>
    private void StopFollowingStems()
    {
        var step = _watchedStep;
        var path = _stemsPath;
        _watchedStep = null;
        _stemsPath = null;
        if (step is null || path is null) return;
        step.PropertyChanged -= OnStemsStepChanged;
        if (step.State == AnalysisState.Running) Reporter.Cancelled(path, AnalysisSteps.Stems);
    }

    /// <summary>Any thread: the reporter's thread.</summary>
    private void OnStemsStepChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not AnalysisStepStatus step) return;
        var status = _stemsStatus.Create(step.State, step.Progress, step.Message);
        Apply(_stemsGeneration, () =>
        {
            if (!ReferenceEquals(step, _watchedStep)) return;
            if (Analysis.Get<StemsStatus>() is { State: StemsState.Ready }) return;
            PublishStems(status);
        });
    }

    private void PublishStems(StemsStatus status)
    {
        if (Equals(Analysis.Get<StemsStatus>(), status)) return;
        Analysis.Set(status);
        AnalysisUpdated?.Invoke();
    }

    /// <summary>Apply a result on the app thread, unless a newer load has superseded
    /// the run that produced it. A throwing apply is logged, not left to the app thread.</summary>
    private void Apply(int generation, Action apply) => Apply(generation, apply, superseded: () => { });

    /// <summary>As <see cref="Apply(int, Action)"/>, running <paramref name="superseded"/> instead when a newer load has taken the
    /// deck (to give back what the result holds).</summary>
    private void Apply(int generation, Action apply, Action superseded) => _appThread.Post(() =>
    {
        if (generation != _generation)
        {
            superseded();
            return;
        }
        try { apply(); }
        catch (Exception ex) { _log.Error($"applying analysis result failed: {ex.Message}"); }
    });

    private async Task<KeyAnalysis?> ComputeKeyAsync(DecodedTrack track, CancellationToken ct)
    {
        try
        {
            try { var cached = await _keyStore.TryGetAsync(track.FilePath); if (cached is not null) return cached; }
            catch (Exception ex) { _log.Error($"key cache lookup failed: {ex.Message}"); }

            var key = await _keyAnalyzer.AnalyzeAsync(track, reporter: Reporter, ct: ct);

            try { await _keyStore.PutAsync(track.FilePath, key); }
            catch (Exception ex) { _log.Error($"key cache write failed: {ex.Message}"); }

            return key;
        }
        catch (Exception ex)
        {
            // Cancelled runs (a newer load superseded this one) end however they end; stay silent.
            if (!ct.IsCancellationRequested)
            {
                _log.Error($"key analysis failed: {ex.Message}");
            }
            return null;
        }
    }

    /// <summary>Basic (BPM/beats) + key analysis for the in-memory <see cref="TrackLoading.Load"/>
    /// path, run concurrently — same shape as <see cref="KickOffAnalysisFor"/>. Deck plays
    /// immediately; the beat grid and key each appear the moment they are ready, neither waiting
    /// for the other. Awaited by <see cref="KickOffAnalysis"/> before it starts the advanced
    /// (stems) phase when stems may not overlap.</summary>
    private async Task RunBasicPhaseAsync(
        DecodedTrack track, Task<IBasicAnalysisRequest> request, int generation, CancellationToken ct)
    {
        var basicTask = CompleteBasicAsync(request, track);
        var keyTask   = ComputeKeyAsync(track, ct);

        // Basic and key are independent results: one failing must not discard the other, and
        // each is applied as soon as it lands (the key used to wait for the beat grid, which is
        // the slower of the two).
        var applied = await Task.WhenAll(
            ApplyBasicAsync(basicTask, generation, ct),
            ApplyKeyAsync(keyTask, generation, ct));

        if (applied.Any(updated => updated))
        {
            Apply(generation, () => AnalysisUpdated?.Invoke());
        }
    }

    private async Task<BasicAnalysis> CompleteBasicAsync(Task<IBasicAnalysisRequest> request, DecodedTrack track) =>
        await (await request).CompleteAsync(track);

    private async Task<bool> ApplyBasicAsync(Task<BasicAnalysis> basicTask, int generation, CancellationToken ct)
    {
        try
        {
            var basic = await basicTask;
            _log.Info($"analysis: {basic.Bpm:F1} BPM, {basic.BeatTimes.Length} beats, {basic.DownbeatTimes.Length} downbeats");
            Apply(generation, () => _setDetectedBasic(basic));
            return true;
        }
        catch (Exception ex)
        {
            // Cancelled runs (a newer load superseded this one) end however they end; stay silent.
            if (!ct.IsCancellationRequested)
            {
                _log.Error($"background analysis failed: {ex.Message}");
            }
            return false;
        }
    }

    private async Task<bool> ApplyKeyAsync(Task<KeyAnalysis?> keyTask, int generation, CancellationToken ct)
    {
        try
        {
            var key = await keyTask;
            if (key is null) return false;
            _log.Info($"key: {key.Key?.ToCamelot()}");
            Apply(generation, () => Analysis.Set(key));
            return true;
        }
        catch (Exception ex)
        {
            // Cancelled runs (a newer load superseded this one) end however they end; stay silent.
            if (!ct.IsCancellationRequested)
            {
                _log.Error($"background analysis failed: {ex.Message}");
            }
            return false;
        }
    }

    /// <summary>Stem separation for the in-memory <see cref="TrackLoading.Load"/> path.
    /// Slower and isolated from playback; on completion, auto-switches the deck to
    /// stem-mix playback via the <c>onStemsReady</c> callback handed in at construction.
    /// Awaited by <see cref="KickOffAnalysis"/> after the basic phase completes.</summary>
    private async Task RunAdvancedPhaseAsync(DecodedTrack track, ReadOnlyMemory<float>? mixture, int generation, CancellationToken ct)
    {
        // Stems run independently of the BPM pipeline — slower (stem worker takes 30-180s
        // on CPU for one track) and isolated from playback. Cached on disk so we only
        // pay the cost the first time a track is loaded ever.
        if (!_stems.IsAvailableFor(track.FilePath))
        {
            _log.Warn("stems skipped: stem worker not available");
            return;
        }

        await ApplyStemsAsync(_stems.RunAsync(track, ct), track.FilePath, mixture, generation, ct);
    }

    /// <inheritdoc/>
    public void EraseVocalRegion(double startSec, double endSec) =>
        EditVocals((store, path) => store.AddAsync(path, new VocalRegionChange(startSec, endSec, VocalRegionEditKind.Erase)));

    /// <inheritdoc/>
    public void RestoreVocalRegions() => EditVocals((store, path) => store.ClearAsync(path));

    /// <summary>Saves a hand edit of the vocal bars, then re-sets the deck's bars from the detected ones plus every saved edit.
    /// Nothing happens before the deck's stems have produced bars. <paramref name="save"/> runs on the pool, when the deck may
    /// already hold another track, so it is handed the path of the track the edit was made on.</summary>
    private void EditVocals(Func<IVocalRegionEditStore, string, Task> save)
    {
        if (_vocalsPath is not { } path) return;
        int generation = _generation;
        var detected = _detectedVocals;
        _ = Task.Run(async () =>
        {
            try
            {
                await save(_vocalEdits, path);
                var regions = _vocalRegionsFactory.Create(detected, await _vocalEdits.GetAsync(path));
                Apply(generation, () =>
                {
                    Analysis.Set(regions);
                    AnalysisUpdated?.Invoke();
                });
            }
            catch (Exception ex) { _log.Error($"vocal bar edit failed: {ex.Message}"); }
        });
    }

    /// <summary>The track's saved vocal-bar edits; none when the store fails (the bars then show as detected).</summary>
    private async Task<IReadOnlyList<VocalRegionChange>> EditsAsync(string filePath)
    {
        try { return await _vocalEdits.GetAsync(filePath); }
        catch (Exception ex)
        {
            _log.Error($"vocal bar edits unavailable: {ex.Message}");
            return [];
        }
    }

    /// <summary>The decoded track as the mixture its stems must sum back to, or null when it is not at the
    /// stems' rate and layout (48 kHz stereo) and so cannot line up with them.</summary>
    private ReadOnlyMemory<float>? MixtureOf(AudioSamples audio) =>
        audio.SampleRate == AudioFileDecoder.TargetSampleRate && audio.Channels == AudioFileDecoder.TargetChannels
            ? audio.Samples.Memory
            : null;

    /// <summary>Awaits a started stem run, makes the stems sum back to <paramref name="mixture"/> (off the app
    /// thread: one pass over every stem, tens of ms for a long track), and applies them on the app thread if
    /// its load is still current.</summary>
    private async Task ApplyStemsAsync(Task<StemAnalysis> run, string filePath, ReadOnlyMemory<float>? mixture, int generation, CancellationToken ct)
    {
        StemSamples? samples = null;
        IPreparedStems? provider = null;
        try
        {
            var r = await run;
            samples = r.Samples;
            ct.ThrowIfCancellationRequested();
            // All stems up then plays the original, not the separation model's estimate of it (when they match it).
            _stemMixture.Balance(samples, mixture is { } m ? m.Span : ReadOnlySpan<float>.Empty);
            // The stem-mix provider (its stretcher and resampler) is built here too, off the app thread, so the switch on
            // the app thread is only a reference handover to the audio thread.
            provider = _buildStemProvider(samples);
            var vocals = _vocalRegionsFactory.Create(r.Vocals, await EditsAsync(filePath));
            var built = provider;
            var stems = samples;
            // Everything below touches Analysis and the live audio graph, so it runs on
            // the app thread, and only if this track is still the one on the deck.
            Apply(generation, () =>
            {
                Analysis.Set(r.Paths);
                Analysis.Set(new StemsStatus(StemsState.Ready));
                // Vocal regions must be Set LAST — DeckSession subscribes to
                // VocalRegionsReady to re-emit the deck's presence layer.
                _detectedVocals = r.Vocals;
                _vocalsPath = filePath;
                Analysis.Set(vocals);
                _log.Info($"stems ready: {Path.GetDirectoryName(r.Paths.Vocals)}");
                AnalysisUpdated?.Invoke();

                // Auto-switch this deck to stem-mix playback so per-stem mute is live. The deck owns them from here.
                _onStemsReady(built, stems);
            }, superseded: () =>
            {
                // A newer load took the deck: nobody will play these stems.
                built.Dispose();
                stems.Release();
            });
        }
        catch (Exception ex)
        {
            provider?.Dispose();
            samples?.Release();
            // Cancelled runs (a newer load superseded this one) end however they end; stay silent.
            if (!ct.IsCancellationRequested)
            {
                _log.Error($"stem analysis failed: {ex.Message}");
                Apply(generation, () => PublishStems(new StemsStatus(StemsState.Failed, 0, ex.Message)));
            }
        }
    }
}
