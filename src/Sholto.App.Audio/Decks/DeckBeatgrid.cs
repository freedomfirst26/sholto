using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Stores;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Loading;
using Sholto.Data.Logging;
using Sholto.Music;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// Beatgrid adjustment model, extracted out of <see cref="Deck"/>.
///
/// madmom's detection (the <see cref="BasicAnalysis"/> returned by the analysis
/// provider) is treated as IMMUTABLE — kept in <c>_detectedBasic</c> and never
/// overwritten. Alongside it this class holds exactly two <see cref="Beatgrid"/>
/// values and nothing else:
///     _detected  — the detection reduced to (anchor, beat period, beats/bar)
///     _effective = _detected.AtBpm(override).ShiftedBy(offset) at the live duration
/// and the grid the user sees is _effective materialised. The detected grid's
/// tempo and phase are the reported Bpm and DownbeatTimes[0] — see
/// <see cref="SetDetectedBasic"/>. The pair (_bpmOverride, _offsetSec) is the entire manual
/// correction — tiny, nullable, persisted per-track via
/// <see cref="GridAdjustmentPut"/>, and reloaded on the next load. Null
/// override + zero offset = pristine detection. This is the Rekordbox/Serato
/// model (store an anchor + BPM, not a mutated array) and guarantees beats and
/// downbeats can never drift out of sync the way piecemeal array edits could.
///
/// Deck owns the sample count, current file path and live <see cref="TrackAnalysis"/>
/// (all three are also used by Deck's other components / playback), so they're
/// handed in as accessor delegates rather than via a back-reference to Deck.
/// <see cref="_raiseAnalysisUpdated"/> is the one exception to "no reaching back
/// into Deck" — regenerating the grid needs to fire Deck's own
/// <c>AnalysisUpdated</c> event (which many unrelated Deck operations also
/// fire), so Deck hands in the single delegate that raises it rather than this
/// class exposing its own parallel event Deck would just forward.
/// <see cref="_shiftLoop"/> is a narrow delegate onto <see cref="DeckLooping.ShiftLoop"/>
/// — grid nudges move an in-flight loop by the same delta so it doesn't
/// desync from the beat it was set on.
/// </summary>
internal sealed class DeckBeatgrid : IDeckBeatgrid
{
    private const double SameBpmTolerance = 1e-6;
    private const double NoOffsetToleranceSec = 1e-9;

    private readonly Func<long> _sampleCount;
    private readonly Func<string?> _currentFilePath;
    private readonly Func<TrackAnalysis> _analysis;
    private readonly Action _raiseAnalysisUpdated;
    private readonly Action<double> _shiftLoop;
    // Persists the manual (bpmOverride, offsetSec) correction per track — a
    // constructor parameter (not a settable property) so a DeckBeatgrid can
    // never exist without one. Never null: the composition root hands in
    // NullGridAdjustmentStore / DeferredGridAdjustmentStore while the DB
    // isn't open yet, so this class never has to ask "is there a cache".
    private readonly IGridAdjustmentStore _gridStore;
    // The one "no grid" value, handed in rather than spelled out here.
    private readonly Beatgrid _emptyGrid;
    private readonly ILog _log;

    public DeckBeatgrid(
        Func<long> sampleCount,
        Func<string?> currentFilePath,
        Func<TrackAnalysis> analysis,
        Action raiseAnalysisUpdated,
        Action<double> shiftLoop,
        IGridAdjustmentStore gridStore,
        IBeatgridFactory beatgrids,
        ILog log)
    {
        _sampleCount = sampleCount;
        _currentFilePath = currentFilePath;
        _analysis = analysis;
        _raiseAnalysisUpdated = raiseAnalysisUpdated;
        _shiftLoop = shiftLoop;
        _gridStore = gridStore;
        _emptyGrid = beatgrids.None();
        _log = log;
        _detected = _emptyGrid;
        _effective = _emptyGrid;
    }

    /// <inheritdoc/>
    public bool IsGridNudged { get; private set; }
    /// <inheritdoc/>
    public event Action<bool>? GridNudgedChanged;
    /// <inheritdoc/>
    public event Action<Beatgrid, Beatgrid>? GridAdjusted;

    // Counts tracks: a store read that comes back after the deck went on to another one is recognised by it. The file path alone
    // cannot tell, because it only changes once the new track lands.
    private int _trackNumber;

    private void SetGridNudged(bool v)
    {
        if (IsGridNudged == v) return;
        IsGridNudged = v;
        GridNudgedChanged?.Invoke(v);
    }

    private BasicAnalysis? _detectedBasic;  // immutable madmom detection (peaks + version-3 arrays)

    /// <summary>The detected grid: madmom's detection reduced to its four
    /// numbers (reported tempo, first-downbeat phase). Immutable baseline — the user's corrections never
    /// write here, they produce <see cref="_effective"/>.
    /// Replaces what used to be loose fields (anchor, beats-per-bar, BPM).</summary>
    private Beatgrid _detected;

    /// <summary>The grid the user actually sees: <see cref="_detected"/> with
    /// the current correction applied, at the current track duration. Recomputed
    /// by <see cref="RegenerateGrid"/>, which is the only writer.</summary>
    private Beatgrid _effective;

    // The manual correction itself. Kept as the (nullable override, offset) pair
    // rather than folded into _effective because that pair is what is PERSISTED
    // per track, and because null-override is meaningful: it means "follow the
    // detection", so re-detecting or resetting restores it exactly.
    private double? _bpmOverride;            // null = use the detected BPM
    private double _offsetSec;               // phase shift applied to the whole grid

    // The grid saved positions were last matched to the audio on, when that is not the detected one: a two-point or an
    // imported grid. BPM steps on top of it carry positions by beat number, so ResetGrid undoes those steps first and
    // only then goes back to the detection by nearest beat. Null = the detected grid.
    private Beatgrid? _matchedGrid;

    /// <summary>Effective BPM: explicit override if any, else the detected
    /// tempo.</summary>
    private double EffectiveBpm => _bpmOverride ?? _detected.Bpm;

    /// <summary>Clear detection + adjustment for a fresh track. Called from
    /// <c>Deck.BeginLoad</c>. Not on <see cref="IDeckBeatgrid"/> — only Deck
    /// itself calls this, via its concrete field.</summary>
    internal void ResetForNewTrack()
    {
        _trackNumber++;
        _detectedBasic = null;
        _detected = _emptyGrid;
        _effective = _emptyGrid;
        _bpmOverride = null;
        _offsetSec = 0.0;
        _matchedGrid = null;
        SetGridNudged(false);
    }

    /// <summary>Everything <see cref="ResetForNewTrack"/> clears, to put back if the new track never lands.</summary>
    internal BeatgridSnapshot TakeSnapshot() => new(_detectedBasic, _detected, _effective, _bpmOverride, _offsetSec, _matchedGrid, IsGridNudged);

    /// <summary>The track <paramref name="before"/> was taken of is the deck's again. Publishes nothing: the analysis it goes with
    /// carries the grid already.</summary>
    internal void Restore(BeatgridSnapshot before)
    {
        _trackNumber++;
        _detectedBasic = before.DetectedBasic;
        _detected = before.Detected;
        _effective = before.Effective;
        _bpmOverride = before.BpmOverride;
        _offsetSec = before.OffsetSec;
        _matchedGrid = before.MatchedGrid;
        SetGridNudged(before.IsNudged);
    }

    /// <summary>Store madmom's freshly-detected analysis as the immutable
    /// baseline, fetch any saved per-track correction, and publish the grid
    /// with that correction applied. Called from Deck's analysis-landed paths
    /// instead of <c>Analysis.Set(basic)</c> directly, so a track that was
    /// hand-tuned in a previous session shows the tuned grid the moment
    /// detection lands. Not on <see cref="IDeckBeatgrid"/> — only Deck's
    /// background analysis callbacks call this, via its concrete field.
    /// async void: invoked fire-and-forget from the background analysis task,
    /// same threading contract as the rest of the analysis pipeline.</summary>
    internal async void SetDetectedBasic(BasicAnalysis basic)
    {
        _detectedBasic = basic;

        // Recover the four numbers from the analysis arrays. Beats-per-bar is
        // the only one that is genuinely lost across the analysis cache (which
        // stores arrays, version 3), so the array-reading Beatgrid constructor reads it back
        // from their spacing — once, here at the boundary. Tempo and phase come
        // straight from the cached grid (reported BPM, first detected downbeat).
        // Duration is filled in per regeneration from the live sample count.
        _detected = new Beatgrid(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm, 0.0);

        // Publish the pristine detection immediately so the grid appears with
        // no perceptible delay, then apply any saved correction once the
        // (fast, local) DB read returns. Capture the path so a track swap
        // mid-fetch can't apply the wrong track's adjustment.
        string? path = _currentFilePath();
        int track = _trackNumber;
        RegenerateGrid();

        if (path is not null)
        {
            try
            {
                var adj = await _gridStore.TryGetAsync(path, BeatgridAnalyzer.GridVersion);
                // Bail if the user swapped tracks, or only began to, while we were reading.
                if (!IsCurrent(path, track)) return;
                if (adj is not null)
                {
                    ApplyGridAdjustment(adj.BpmOverride, adj.OffsetSec);
                    await RecoverMatchedGridAsync(path, track);
                }
                else
                    await ApplyImportedGridAsync(path, track);
            }
            catch (Exception ex)
            {
                _log.Error($"grid adjustment load failed: {ex.Message}");
            }
        }
    }

    /// <summary>The deck still holds the track a store read was started for.</summary>
    private bool IsCurrent(string path, int track) => track == _trackNumber && path == _currentFilePath();

    /// <summary>Turn a steady-tempo grid imported from another library (rekordbox) into this track's ordinary saved
    /// adjustment, the first time its analysis lands with no adjustment of the DJ's own. The imported first downbeat
    /// becomes the offset from the detected anchor; a BPM equal to the detected one is no override. Does not raise
    /// <see cref="GridAdjusted"/>: imported cues are audio positions and must stay where they are.</summary>
    private async Task ApplyImportedGridAsync(string path, int track)
    {
        var imp = await _gridStore.TryGetImportedAsync(path);
        if (imp is not { } grid || !IsCurrent(path, track)) return;
        double? bpmOverride = Math.Abs(grid.Bpm - _detected.Bpm) < SameBpmTolerance ? null : grid.Bpm;
        double offsetSec = grid.DownbeatSec - _detected.AnchorSec;
        ApplyGridAdjustment(bpmOverride, offsetSec);
        _matchedGrid = _effective;
        await _gridStore.PutAsync(path, bpmOverride, offsetSec, BeatgridAnalyzer.GridVersion);
        _log.Info($"imported grid applied: {grid.Bpm:F2} BPM, downbeat {grid.DownbeatSec:F3}s");
    }

    /// <summary>Work out <see cref="_matchedGrid"/> for an adjustment saved in an earlier session, which kept only the
    /// override and the offset: a downbeat moved by more than a bar came from two clicked points; a tempo nearer the
    /// imported one than the detected one started from the import; anything else is BPM steps and nudges.</summary>
    private async Task RecoverMatchedGridAsync(string path, int track)
    {
        if (_bpmOverride is not { } bpm) return;   // the detected tempo: nothing to tell apart
        var loaded = _effective;
        if (Math.Abs(_offsetSec) > loaded.BarPeriodSec)
        {
            _matchedGrid = loaded;
            return;
        }
        var imp = await _gridStore.TryGetImportedAsync(path);
        if (imp is not { } grid || !IsCurrent(path, track) || _matchedGrid is not null) return;
        if (Math.Abs(bpm - grid.Bpm) < Math.Abs(bpm - _detected.Bpm))
            _matchedGrid = loaded.AtBpm(grid.Bpm).PivotedAt(grid.DownbeatSec);
    }

    /// <inheritdoc/>
    public void ApplyGridAdjustment(double? bpmOverride, double offsetSec)
    {
        _bpmOverride = bpmOverride;
        _offsetSec = offsetSec;
        _matchedGrid = null;
        bool adjusted = bpmOverride is not null || Math.Abs(offsetSec) > NoOffsetToleranceSec;
        SetGridNudged(adjusted);
        RegenerateGrid();
    }

    /// <summary>Rebuild the effective grid from the detected baseline plus the
    /// current (override, offset), publish it as a derived BasicAnalysis, and
    /// move any active loop to track the offset delta. No-op until detection
    /// lands.
    ///
    /// Duration is re-read every time rather than stored on the detected grid:
    /// detection can land before the exact sample count is known.</summary>
    private void RegenerateGrid()
    {
        var detected = _detectedBasic;
        if (detected is null || detected.Bpm <= 0) return;

        double durationSec = _sampleCount() / (double)AudioFileDecoder.TargetSampleRate;
        _effective = detected.AdjustedGrid(_detected, _bpmOverride, _offsetSec, durationSec);

        var (beats, downs) = _effective.Materialise();
        if (downs.Length == 0) return;

        // Derived analysis keeps the detected waveform peaks; only BPM + grid
        // arrays change. Bpm reflects the effective (possibly overridden) value
        // so loop-length math and the BPM display follow the correction.
        _analysis().Set(detected with
        {
            Bpm = EffectiveBpm, BeatTimes = beats, DownbeatTimes = downs
        });
        _raiseAnalysisUpdated();
    }

    /// <inheritdoc/>
    public void AdjustBpm(double deltaBpm)
    {
        var detected = _detectedBasic;
        if (detected is null || detected.Bpm <= 0) return;
        double detectedBpm = _detected.Bpm;
        double current = EffectiveBpm;
        double next = Math.Clamp(current + deltaBpm, 20.0, 400.0);
        var before = _effective;
        // Snapping back to exactly the detected BPM clears the override (null).
        _bpmOverride = Math.Abs(next - detectedBpm) < SameBpmTolerance ? null : next;
        RegenerateGrid();
        AfterAdjustment();
        RaiseGridAdjusted(before, _effective);
        _log.Info($"BPM {(_bpmOverride is null ? "→ detected" : $"override → {_bpmOverride:F2}")} (Δ{deltaBpm:+0.00;-0.00})");
    }

    /// <inheritdoc/>
    public void NudgeGrid(int beats)
    {
        var detected = _detectedBasic;
        if (detected is null) return;
        double bpm = EffectiveBpm;
        if (bpm <= 0) return;
        double delta = new BeatRate(bpm).SecondsFor(beats);
        var before = _effective;
        _shiftLoop(delta);
        _offsetSec += delta;
        RegenerateGrid();
        AfterAdjustment();
        RaiseGridAdjusted(before, _effective);
        _log.Info($"grid offset {beats:+#;-#;0} beat ({_offsetSec*1000:+0.0;-0.0} ms total)");
    }

    /// <inheritdoc/>
    public void NudgeGridFine(double seconds)
    {
        if (_detectedBasic is null || seconds == 0.0) return;
        var before = _effective;
        _shiftLoop(seconds);
        _offsetSec += seconds;
        RegenerateGrid();
        AfterAdjustment();
        RaiseGridAdjusted(before, _effective);
        _log.Info($"grid offset fine ({_offsetSec*1000:+0.0;-0.0} ms total)");
    }

    /// <inheritdoc/>
    public void SetGridFromTwoPoints(double tA, double tB)
    {
        var detected = _detectedBasic;
        if (detected is null) return;
        if (tB < tA) (tA, tB) = (tB, tA);
        double span = tB - tA;
        if (span < 0.5) { _log.Warn("two-point: points too close — ignored"); return; }

        double detectedBpm = _detected.Bpm;
        double curBpm = EffectiveBpm;
        if (curBpm <= 0) return;
        int beatsPerBar = _detected.BeatsPerBar;
        double barPeriodCur = (60.0 / curBpm) * beatsPerBar;
        int bars = Math.Max(1, (int)Math.Round(span / barPeriodCur));

        double newBeatPeriod = (span / bars) / beatsPerBar;
        double newBpm = Math.Clamp(60.0 / newBeatPeriod, 20.0, 400.0);

        var before = _effective;
        _bpmOverride = Math.Abs(newBpm - detectedBpm) < SameBpmTolerance ? null : newBpm;
        _offsetSec = tA - _detected.AnchorSec;   // make tA a downbeat
        RegenerateGrid();
        _matchedGrid = _effective;
        AfterAdjustment();
        RaiseGridRefitted(before, _effective);
        _log.Info($"two-point grid: {bars} bar(s) in {span:F3}s → {newBpm:F3} BPM, anchor {tA:F3}s");
    }

    /// <inheritdoc/>
    public void ResetGrid()
    {
        // No detected grid: nothing to reset, and until a new track lands the current path is still the previous track's.
        if (_detectedBasic is null) return;
        var before = _effective;
        _bpmOverride = null;
        _offsetSec = 0.0;
        RegenerateGrid();
        SetGridNudged(false);
        string? path = _currentFilePath();
        if (path is not null)
            _ = _gridStore.PutAsync(path, null, 0.0, BeatgridAnalyzer.GridVersion);
        // Undo in steps, so a listener can undo each: the BPM steps (same anchor), the nudges (same tempo), then a
        // two-point or imported grid. Steps that change nothing are not raised.
        var matched = (_matchedGrid ?? _effective) with { DurationSec = _effective.DurationSec };
        _matchedGrid = null;
        var tempoUndone = before with { BeatPeriodSec = matched.BeatPeriodSec, DurationSec = matched.DurationSec };
        RaiseGridAdjusted(before, tempoUndone);
        RaiseGridAdjusted(tempoUndone, matched);
        RaiseGridRefitted(matched, _effective);
        _log.Info("grid reset to detected");
    }

    /// <summary>Tell <see cref="GridAdjusted"/> listeners the DJ moved the grid from <paramref name="before"/> to
    /// <paramref name="after"/>, when the two really differ. Only the DJ's own adjustments
    /// call this; loading and analysis never do.</summary>
    private void RaiseGridAdjusted(Beatgrid before, Beatgrid after)
    {
        if (before == after) return;
        GridAdjusted?.Invoke(before, after);
    }

    /// <summary>As <see cref="RaiseGridAdjusted"/>, for a grid laid afresh over the audio (two points, or off a two-point
    /// or imported grid) rather than stepped in tempo. Listeners tell the two apart by the anchor, so when the old and
    /// new downbeats happen to coincide the old grid is named by its next downbeat: the same grid, another anchor.</summary>
    private void RaiseGridRefitted(Beatgrid before, Beatgrid after)
    {
        bool looksLikeTempoStep = before.AnchorSec == after.AnchorSec && before.BeatPeriodSec != after.BeatPeriodSec;
        RaiseGridAdjusted(looksLikeTempoStep ? before.ShiftedBy(before.BarPeriodSec) : before, after);
    }

    /// <summary>Mark nudged + persist the (override, offset) pair. Clears the
    /// nudged flag (and would let the loop band go back to theme colour) when
    /// both are back to neutral.</summary>
    private void AfterAdjustment()
    {
        bool adjusted = _bpmOverride is not null || Math.Abs(_offsetSec) > NoOffsetToleranceSec;
        SetGridNudged(adjusted);
        string? path = _currentFilePath();
        if (path is not null)
            _ = _gridStore.PutAsync(path, _bpmOverride, _offsetSec, BeatgridAnalyzer.GridVersion);
    }
}
