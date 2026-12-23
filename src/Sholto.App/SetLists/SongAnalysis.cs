using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongAnalysis"/>
/// <remarks>Every <see cref="AnalyzeSongs"/> is answered with at least one <see cref="SongAnalysisProgressChanged"/>: the run's
/// own when it starts, the current one when another analysis is running, an empty one when there is nothing to do. Ids the
/// catalog does not know are left out, and an id given twice counts once. Only its own run is ever cancelled.</remarks>
public sealed class SongAnalysis(ILibraryAnalysisRunner runner, ILibraryCatalog catalog, IEventPublisher publisher, ILog log) : ISongAnalysis
{
    private readonly ILibraryAnalysisRunner _runner = runner;
    private readonly ILibraryCatalog _catalog = catalog;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILog _log = log;

    // Running is true only while the runner is busy with this class's own run.
    private SongAnalysisProgressChanged _progress;

    public void Handle(in AnalyzeSongs command)
    {
        if (_runner.IsRunning)
        {
            _log.Warn($"{command.Origin.GestureName}: an analysis is already running, refused");
            _publisher.Publish(_progress);
            return;
        }

        var paths = PathsOf(command.TrackIds);
        if (_runner.TryStart(paths, Report)) return;

        _log.Info($"{command.Origin.GestureName}: nothing to analyse ({paths.Count} known songs), or no library database yet");
        Report(new LibraryAnalysisProgress(0, 0, 0, false));
    }

    public void Handle(in CancelSongAnalysis command)
    {
        if (!_progress.Running) return;
        _log.Info($"{command.Origin.GestureName}: cancelling");
        _runner.Cancel();
    }

    /// <summary>The files of the known ids, in the order asked for.</summary>
    private List<string> PathsOf(IReadOnlyList<Guid> trackIds)
    {
        var pathById = new Dictionary<Guid, string>();
        foreach (var song in _catalog.All)
            if (song.TrackId != Guid.Empty) pathById[song.TrackId] = song.FilePath;

        var paths = new List<string>(trackIds.Count);
        foreach (var id in trackIds)
            if (pathById.Remove(id, out var path)) paths.Add(path);
        return paths;
    }

    private void Report(LibraryAnalysisProgress progress)
    {
        _progress = new SongAnalysisProgressChanged(progress.Done, progress.Failed, progress.Total, progress.Running);
        _publisher.Publish(_progress);
    }
}
