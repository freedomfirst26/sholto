using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Data.Appearance;

namespace Sholto.App.Analysis.Analyzers;

/// <summary>
/// First-pass track analysis: waveform peaks (with per-band amplitudes), BPM,
/// beat timestamps, and real downbeats. Everything needed to render the track
/// + beat-grid in one record.
/// </summary>
/// <param name="RawBeatTimes">The tracker's own beat detections, kept so a later change to the fitter does not mean
/// re-running the tracker, and so the grid can be measured against them. Null for blobs older than v8.</param>
/// <param name="RawDownbeatTimes">The tracker's downbeat detections; null for blobs older than v8.</param>
/// <param name="GridHealth">How the grid sat on the raw beats when it was made; null for blobs older than v8.</param>
/// <param name="LoudnessLufs">Integrated loudness (EBU R128, gated), in LUFS, what auto gain levels the deck by. Null for
/// blobs older than v9 (filled in on the next load, see <see cref="LoudnessBackfillAnalysisDecorator"/>) and for a
/// silent track.</param>
public sealed record BasicAnalysis(
    WaveformPeaks Peaks,
    double Bpm,
    double[] BeatTimes,
    double[] DownbeatTimes,
    double[]? RawBeatTimes = null,
    double[]? RawDownbeatTimes = null,
    GridHealth? GridHealth = null,
    double? LoudnessLufs = null)
{
    /// <summary>The constant-spacing grid behind the analysis arrays, as long as the peaks (the track).</summary>
    public Beatgrid TrackGrid() =>
        new(BeatTimes, DownbeatTimes, Bpm, Peaks.Min.Length * Peaks.SecondsPerPeak);

    public Beatgrid AdjustedGrid(Beatgrid detected, double? bpmOverride, double offsetSec, double durationSec)
    {
        if (durationSec <= 0) durationSec = BeatTimes.Length > 0 ? BeatTimes[^1] + 1 : 1;

        // No override → keep the detected period untouched rather than
        // round-tripping it through BPM and back.
        var baseline = bpmOverride is { } bpm ? detected.AtBpm(bpm) : detected;
        return (baseline with { DurationSec = durationSec }).ShiftedBy(offsetSec);
    }
}
