using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongAnalysis"/>
/// <remarks>Not written yet: both commands do nothing.</remarks>
public sealed class SongAnalysis(ILibraryAnalysisRunner runner, ILibraryCatalog catalog, IEventPublisher publisher, ILog log) : ISongAnalysis
{
    private readonly ILibraryAnalysisRunner _runner = runner;
    private readonly ILibraryCatalog _catalog = catalog;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILog _log = log;

    public void Handle(in AnalyzeSongs command) { }

    public void Handle(in CancelSongAnalysis command) { }
}
