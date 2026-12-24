using Sholto.App.Audio.BatchAnalysis;
using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Browsing;

/// <inheritdoc cref="ILibraryAnalysisRunner"/>
/// <remarks>
/// Songs the catalog does not know are left out; the batch analyser skips the ones already analysed.
/// <para>Progress comes back from worker threads and is posted onto the app thread before it is counted and reported:
/// Skipped and Finished count as done, Failed as failed. The first report (nothing done, running) comes before
/// <see cref="TryStart"/> returns; the last one has Running false. Rows follow along: a spinner while a song is being
/// analysed, its BPM and key when it finishes, the failure when it fails (not when the run was cancelled). A song that is
/// also on a deck can have its spinner cleared by the batch: rare, accepted.</para>
/// </remarks>
public sealed class LibraryAnalysisRunner(ILibraryBatchAnalyzerFactory analyzers, ILibraryCatalog catalog, ILibrarySession library,
    IAppThread appThread, ILog log) : ILibraryAnalysisRunner
{
    private readonly ILibraryBatchAnalyzerFactory _analyzers = analyzers;
    private readonly ILibraryCatalog _catalog = catalog;
    private readonly ILibrarySession _library = library;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = log;

    private CancellationTokenSource? _run;
    private Action<LibraryAnalysisProgress>? _report;
    private int _done;
    private int _failed;
    private int _total;

    public bool IsRunning => _run is not null;

    public bool TryStart(IReadOnlyList<string> paths, Action<LibraryAnalysisProgress> report)
    {
        if (_run is not null) return false;
        var known = paths.Where(p => _catalog.TryFind(p, out _, out _)).ToArray();
        if (known.Length == 0 || _analyzers.Create() is not { } analyzer) return false;

        var run = new CancellationTokenSource();
        _run = run;
        _report = report;
        _done = 0;
        _failed = 0;
        _total = known.Length;
        _log.Info($"started: {known.Length} songs");
        Report();
        _ = RunAsync(analyzer, known, run);
        return true;
    }

    public void Cancel() => _run?.Cancel();

    private async Task RunAsync(IBatchAnalyzer analyzer, IReadOnlyList<string> paths, CancellationTokenSource run)
    {
        try
        {
            var progress = new AppThreadProgress<BatchTrackProgress>(_appThread, p => OnTrack(p, run));
            await analyzer.RunAsync(paths, progress, run.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _log.Error($"run failed: {ex.Message}");
        }
        // Posted after every progress report of the run, so the last report carries the final counts.
        _appThread.Post(() => Finish(run));
    }

    private void OnTrack(BatchTrackProgress p, CancellationTokenSource run)
    {
        switch (p.State)
        {
            case BatchTrackState.Started:
                _library.SetBatchAnalyzing(p.Path, true);
                return;
            case BatchTrackState.Finished:
                if (p.Bpm is { } bpm) _library.ApplyReanalysis(p.Path, bpm, p.Key);
                _library.SetBatchAnalyzing(p.Path, false);
                _done++;
                break;
            case BatchTrackState.Skipped:
                _library.SetBatchAnalyzing(p.Path, false);
                _done++;
                break;
            case BatchTrackState.Failed:
                _library.SetBatchAnalyzing(p.Path, false);
                if (!run.IsCancellationRequested && p.Error is { } error) _library.ReportReanalysisFailure(p.Path, error);
                _failed++;
                _log.Error($"failed {p.Path}: {p.Error}");
                break;
            default:
                return;
        }
        Report();
    }

    private void Finish(CancellationTokenSource run)
    {
        run.Dispose();
        _run = null;
        _log.Info($"done: {_done} of {_total}, {_failed} failed");
        Report();
    }

    private void Report() => _report?.Invoke(new LibraryAnalysisProgress(_done, _failed, _total, IsRunning));
}
