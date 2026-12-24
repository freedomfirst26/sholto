using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Browsing;
using Sholto.App.Decks;
using Sholto.App.Transitions;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListStackFactory"/>
public sealed class SetListStackFactory(ILibrarySession library, ILibraryCatalog catalog, ILibraryAnalysisRunner runner,
    ISectionLayoutFactory layouts, IBarFeatureExtractor bars, IVocalRegionsFactory vocals, IAutoLength autoLength, IAppThread appThread, IEventPublisher publisher,
    TimeProvider time, IOptions<SetListOptions> options, ILogFactory logs) : ISetListStackFactory
{
    private readonly ILibrarySession _library = library;
    private readonly ILibraryCatalog _catalog = catalog;
    private readonly ILibraryAnalysisRunner _runner = runner;
    private readonly ISectionLayoutFactory _layouts = layouts;
    private readonly IBarFeatureExtractor _bars = bars;
    private readonly IVocalRegionsFactory _vocals = vocals;
    private readonly IAutoLength _autoLength = autoLength;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly TimeProvider _time = time;
    private readonly IOptions<SetListOptions> _options = options;
    private readonly ILogFactory _logs = logs;

    public SetListStack Create()
    {
        var setLog = _logs.Create("SetLists");
        var songLog = _logs.Create("SongProfiles");
        var stores = new SetListStoreHolder();
        var songs = new SongProfileReader(_library, stores, new AdjustedAnalysisReader(stores),
            new SongProfileFactory(_layouts, _bars, _vocals), _options, songLog);
        var joins = new JoinCheck(new JoinLengths(_autoLength), _options);
        var reader = new SetListReader(stores, songs, new SetListDetailFactory(joins, _options), _appThread);
        return new SetListStack(
            stores,
            reader,
            new SetListQueries(stores, reader, songs, new SongOverviewReader(_library, stores, songLog)),
            new SetListCommands(stores, new SetListEditor(joins, _options), songs, reader, _appThread, _publisher, _time, setLog),
            new SongAnalysis(_runner, _catalog, _publisher, _logs.Create("SongAnalysis")));
    }
}
