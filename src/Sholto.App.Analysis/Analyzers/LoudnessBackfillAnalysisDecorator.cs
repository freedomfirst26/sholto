using Sholto.App.Analysis.Analyzers.Loudness;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stores;
using Sholto.Data.Logging;

namespace Sholto.App.Analysis.Analyzers;

/// <summary>
/// Decorator: fills in the integrated loudness of an analysis that came from a stored blob made before loudness was
/// measured (basic-analysis version 8 and older). Beats, BPM, peaks and grid are kept as stored, so there is no
/// beat-tracker re-run; only the loudness is measured, on a background thread, from the samples the load has already
/// decoded (about 0.1 s of CPU for a six-minute track), then the row is written back so it happens once per track.
/// An analysis that already has a loudness, or a track with no samples, passes through untouched.
/// </summary>
public sealed class LoudnessBackfillAnalysisDecorator(
    IAnalysisProvider inner,
    ILoudnessAnalyzer loudnessAnalyzer,
    IBackgroundWork background,
    IBasicAnalysisStore store,
    ILogFactory logs) : IAnalysisProvider
{
    private readonly IAnalysisProvider _inner = inner;
    private readonly ILoudnessAnalyzer _loudnessAnalyzer = loudnessAnalyzer;
    private readonly IBackgroundWork _background = background;
    private readonly IBasicAnalysisStore _store = store;
    private readonly ILog _log = logs.Create("AnalysisProvider");

    public Task<BasicAnalysis> GetAsync(DecodedTrack track, CancellationToken ct = default) =>
        Begin(track.FilePath, ct).CompleteAsync(track);

    public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default)
    {
        var inner = _inner.Begin(filePath, ct);
        return new BasicAnalysisRequest(async track => await FillAsync(track, await inner.CompleteAsync(track), ct));
    }

    public Task<BasicAnalysis> RecomputeAsync(DecodedTrack track, CancellationToken ct = default) =>
        _inner.RecomputeAsync(track, ct);

    private async Task<BasicAnalysis> FillAsync(DecodedTrack track, BasicAnalysis analysis, CancellationToken ct)
    {
        if (analysis.LoudnessLufs is not null || track.StereoSamples.Length == 0)
            return analysis;

        double? loudness;
        try
        {
            loudness = await _background.RunAsync(
                () => _loudnessAnalyzer.Measure(track.StereoSamples, track.Channels, track.SampleRate), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The stored analysis is still good; the deck just plays without auto gain.
            _log.Error($"loudness backfill failed: {ex.Message}");
            return analysis;
        }
        if (loudness is null) return analysis;

        var filled = analysis with { LoudnessLufs = loudness };
        try { await _store.PutAsync(track.FilePath, filled); }
        catch (Exception ex) { _log.Error($"loudness backfill to {_store.Name} failed: {ex.Message}"); }
        return filled;
    }
}
