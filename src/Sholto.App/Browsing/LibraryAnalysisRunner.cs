using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Browsing;

/// <inheritdoc cref="ILibraryAnalysisRunner"/>
/// <remarks>Not written yet: it starts nothing.</remarks>
public sealed class LibraryAnalysisRunner(ILibraryBatchAnalyzerFactory analyzers, ILibraryCatalog catalog, ILibrarySession library,
    IAppThread appThread, ILog log) : ILibraryAnalysisRunner
{
    private readonly ILibraryBatchAnalyzerFactory _analyzers = analyzers;
    private readonly ILibraryCatalog _catalog = catalog;
    private readonly ILibrarySession _library = library;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = log;

    public bool IsRunning => false;

    public bool TryStart(IReadOnlyList<string> paths, Action<LibraryAnalysisProgress> report) => false;

    public void Cancel() { }
}
