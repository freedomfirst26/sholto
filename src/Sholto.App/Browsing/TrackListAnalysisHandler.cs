using Sholto.Data.Analysis;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;

namespace Sholto.App.Browsing;

/// <summary>
/// Analyse the songs in the Track List in the background (beats and key only: stems stay on deck loads), and
/// cancel it. The list is snapshotted when the command arrives and handed to the <see cref="ILibraryAnalysisRunner"/>,
/// which leaves out songs the catalog does not know.
///
/// <para>Runs on the app thread. Progress is published as <see cref="TrackListAnalysisProgressChanged"/>. A second
/// <see cref="AnalyzeTrackList"/> while its own run is on is ignored; while someone else's run is on it is refused and the
/// progress is published again. Emptying the Track List cancels the run, since the stop button leaves with it. Only its
/// own run is ever cancelled.</para>
/// </summary>
public sealed class TrackListAnalysisHandler : ITrackListAnalysis, IDisposable
{
    private readonly ITrackList _trackList;
    private readonly ILibraryAnalysisRunner _runner;
    private readonly IEventPublisher _publisher;
    private readonly ILog _log;

    // Running is true only while the runner is busy with this handler's own run.
    private LibraryAnalysisProgress _progress = new(0, 0, 0, false);

    public TrackListAnalysisHandler(ITrackList trackList, ILibraryAnalysisRunner runner, IEventPublisher publisher, ILog log)
    {
        _trackList = trackList;
        _runner = runner;
        _publisher = publisher;
        _log = log;
        _trackList.Changed += OnTrackListChanged;
    }

    public void Handle(in AnalyzeTrackList command)
    {
        if (_progress.Running)
        {
            _log.Warn($"{command.Origin.GestureName}: already running, ignored");
            return;
        }
        if (_runner.IsRunning)
        {
            _log.Warn($"{command.Origin.GestureName}: another analysis is running, refused");
            Report(_progress);
            return;
        }

        var paths = _trackList.Entries.Select(e => e.Path).ToArray();
        _log.Info($"{command.Origin.GestureName}: {paths.Length} songs in the list");
        if (_runner.TryStart(paths, Report)) return;

        _log.Info($"{command.Origin.GestureName}: nothing to analyse, or no library database yet");
        Report(new LibraryAnalysisProgress(0, 0, 0, false));
    }

    public void Handle(in CancelTrackListAnalysis command)
    {
        if (!_progress.Running) return;
        _log.Info($"{command.Origin.GestureName}: cancelling");
        _runner.Cancel();
    }

    public void Dispose()
    {
        _trackList.Changed -= OnTrackListChanged;
        if (_progress.Running) _runner.Cancel();
    }

    private void OnTrackListChanged()
    {
        if (_progress.Running && _trackList.Entries.Count == 0) _runner.Cancel();
    }

    private void Report(LibraryAnalysisProgress progress)
    {
        _progress = progress;
        _publisher.Publish(new TrackListAnalysisProgressChanged(progress.Done, progress.Total, progress.Failed, progress.Running));
    }
}
