using Sholto.App.Audio.BatchAnalysis;
using Sholto.Data.Analysis;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Library;

namespace Sholto.App.Browsing;

/// <summary>
/// Analyse the songs in the Track List in the background through the batch analyser (beats and key only:
/// stems stay on deck loads), and cancel it. The songs the catalog knows are snapshotted when the command
/// arrives and handed over; the batch analyser skips the ones already analysed.
///
/// <para>Runs on the app thread. Progress comes back from worker threads and is posted onto the app
/// thread before it is counted and published as <see cref="TrackListAnalysisProgressChanged"/>: Skipped and
/// Finished count as done, Failed as failed. Rows follow along: a spinner while a song is being analysed, its
/// BPM and key when it finishes, the failure when it fails (not when the run was cancelled). One run at a
/// time; a second <see cref="AnalyzeTrackList"/> while one runs is ignored. Emptying the Track List cancels
/// the run, since the stop button leaves with it. A song that is also on a deck can have its spinner cleared by
/// the batch: rare, accepted.</para>
/// </summary>
public sealed class TrackListAnalysisHandler : ITrackListAnalysis, IDisposable
{
    private readonly ITrackList _trackList;
    private readonly ILibraryCatalog _catalog;
    private readonly ILibrarySession _library;
    private readonly ILibraryBatchAnalyzerFactory _analyzers;
    private readonly IAppThread _appThread;
    private readonly IEventPublisher _publisher;
    private readonly ILog _log;
    // Cancelled on Dispose; each run's source is linked to it so disposing the handler stops a run.
    private readonly CancellationTokenSource _lifetime = new();

    private CancellationTokenSource? _run;
    private int _done;
    private int _failed;
    private int _total;

    public TrackListAnalysisHandler(
        ITrackList trackList,
        ILibraryCatalog catalog,
        ILibrarySession library,
        ILibraryBatchAnalyzerFactory analyzers,
        IAppThread appThread,
        IEventPublisher publisher,
        ILog log)
    {
        _trackList = trackList;
        _catalog = catalog;
        _library = library;
        _analyzers = analyzers;
        _appThread = appThread;
        _publisher = publisher;
        _log = log;
        _trackList.Changed += OnTrackListChanged;
    }

    public void Handle(in AnalyzeTrackList command)
    {
        if (_run is not null)
        {
            _log.Warn($"{command.Origin.GestureName}: already running, ignored");
            return;
        }

        var paths = _trackList.Entries.Select(e => e.Path).Where(p => _catalog.TryFind(p, out _, out _)).ToArray();
        var analyzer = paths.Length == 0 ? null : _analyzers.Create();
        if (analyzer is null)
        {
            _log.Info($"{command.Origin.GestureName}: nothing to analyse ({paths.Length} songs, or no library database yet)");
            _publisher.Publish(new TrackListAnalysisProgressChanged(0, 0, 0, false));
            return;
        }

        _run = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _done = 0;
        _failed = 0;
        _total = paths.Length;
        _log.Info($"{command.Origin.GestureName}: {paths.Length} songs");
        Publish();
        _ = RunAsync(analyzer, paths, _run);
    }

    public void Handle(in CancelTrackListAnalysis command)
    {
        if (_run is null) return;
        _log.Info($"{command.Origin.GestureName}: cancelling");
        _run.Cancel();
    }

    public void Dispose()
    {
        _trackList.Changed -= OnTrackListChanged;
        _lifetime.Cancel();
    }

    private void OnTrackListChanged()
    {
        if (_run is not null && _trackList.Entries.Count == 0) _run.Cancel();
    }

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
        // Posted after every progress report of the run, so the last event carries the final counts.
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
        Publish();
    }

    private void Finish(CancellationTokenSource run)
    {
        run.Dispose();
        _run = null;
        _log.Info($"done: {_done} of {_total}, {_failed} failed");
        Publish();
    }

    private void Publish() => _publisher.Publish(new TrackListAnalysisProgressChanged(_done, _total, _failed, _run is not null));
}
