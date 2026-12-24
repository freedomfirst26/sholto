using Sholto.App.Analysis.Pooling;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.BatchAnalysis;
using Sholto.App.Audio.Decoding;
using Sholto.App.Dsp;
using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Loading;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.SetLists;
using Sholto.App.Transitions;

namespace Sholto.App;

/// <summary>Holds the leaves the core shares and builds one <see cref="CoreStack"/> per call.</summary>
public sealed class CoreFactory(
    ITrackScanner trackScanner,
    IKeyAnalysisStore keyStore,
    IStemPresence stemPresence,
    IAnalysisReporter reporter,
    IKeyAnalyzer keyAnalyzer,
    IAudioFileDecoder decoder,
    ICrossfadeCurve crossfade,
    IAppThread appThread,
    IEventPublisher publisher,
    IFrameClock frameClock,
    IStemSeparator stemSeparator,
    IOptions<LoadOptions> loadOptions,
    IOptions<HotCueOptions> hotCueOptions,
    ILogFactory logs,
    IOptions<ManualLoopOptions> manualLoopOptions,
    IOptions<MemoryCueOptions> memoryCueOptions,
    IOptions<RekordboxImportOptions>? rekordboxImportOptions,
    IOptions<AutoGainOptions> autoGainOptions,
    IOptions<MagnetismOptions> magnetismOptions,
    IBufferPool<float> samplePool,
    IOptions<SetListOptions>? setListOptions,
    IOptions<TransitionOptions> transitionOptions,
    ISectionLayoutFactory sectionLayouts,
    IBarFeatureExtractor barFeatures,
    TimeProvider time,
    BatchScheduling? batchScheduling = null,
    IPlaybackActivityReporter? playbackReporter = null) : ICoreFactory
{
    private readonly IBufferPool<float> _samplePool = samplePool;
    // Null while set lists are switched off: no set list stack is built, so nothing handles their commands and queries.
    private readonly IOptions<SetListOptions>? _setListOptions = setListOptions;
    private readonly IOptions<TransitionOptions> _transitionOptions = transitionOptions;
    private readonly ISectionLayoutFactory _sectionLayouts = sectionLayouts;
    private readonly IBarFeatureExtractor _barFeatures = barFeatures;
    private readonly TimeProvider _time = time;
    private readonly IOptions<AutoGainOptions> _autoGainOptions = autoGainOptions;
    private readonly IOptions<MagnetismOptions> _magnetismOptions = magnetismOptions;
    // Null while the rekordbox import is switched off: no import is built, so nothing handles its command.
    private readonly IOptions<RekordboxImportOptions>? _rekordboxImportOptions = rekordboxImportOptions;
    private readonly IOptions<MemoryCueOptions> _memoryCueOptions = memoryCueOptions;
    private readonly IOptions<ManualLoopOptions> _manualLoopOptions = manualLoopOptions;
    private readonly BatchScheduling? _batchScheduling = batchScheduling;
    private readonly IPlaybackActivityReporter? _playbackReporter = playbackReporter;
    private readonly ITrackScanner _trackScanner = trackScanner;
    // The switchable store: a no-op until the database attaches.
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly IStemPresence _stemPresence = stemPresence;
    private readonly IAnalysisReporter _reporter = reporter;
    private readonly IKeyAnalyzer _keyAnalyzer = keyAnalyzer;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly ICrossfadeCurve _crossfade = crossfade;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IFrameClock _frameClock = frameClock;
    private readonly IStemSeparator _stemSeparator = stemSeparator;
    private readonly IOptions<LoadOptions> _loadOptions = loadOptions;
    private readonly IOptions<HotCueOptions> _hotCueOptions = hotCueOptions;
    private readonly ILogFactory _logs = logs;
    // Defaults for now; moves into SholtoOptions once that file is free to change.
    private readonly IOptions<CuePointOptions> _cuePointOptions = Options.Create(new CuePointOptions());
    private readonly IOptions<BatchAnalysisOptions> _batchOptions = Options.Create(new BatchAnalysisOptions());

    public CoreStack Build(IDeckSession deck1, IDeckSession deck2)
    {
        var decks = new DeckPair(deck1, deck2);
        if (_playbackReporter is not null) _ = new PlaybackActivityBinding(decks, _playbackReporter);
        new DeckLevelPublisher(decks, _frameClock, _publisher, new DeckLevelOptions()).Start();
        var catalog = new LibraryCatalog(_publisher);
        var seeds = new LibrarySeeds(catalog);
        var wiring = new LibraryDeckWiring(catalog, decks, new Session(), _reporter, _appThread, _logs.Create("DB"));
        var library = new LibrarySession(
            _trackScanner, _keyStore, _stemPresence, decks, catalog, wiring, seeds, _appThread, _publisher,
            _logs.Create("Library"), _logs.Create("Tags"));
        var snap = new BeatSnap();
        var savedLoopBeats = new SavedLoopBeats();
        var markerWrites = new MarkerWriteQueue();
        var memoryLog = _logs.Create("Memory");
        var memory = new DeckMemory(decks, new DeckTrackSaves(decks, library, _appThread, markerWrites, memoryLog), _appThread, _publisher, snap, savedLoopBeats, _memoryCueOptions, memoryLog);
        var hotCues = new DeckHotCues(decks, new DeckTrackSaves(decks, library, _appThread, markerWrites, _logs.Create("HotCue")), _publisher, _hotCueOptions);
        var cuePoint = new DeckCuePoint(decks, new DeckTrackSaves(decks, library, _appThread, markerWrites, _logs.Create("CuePoint")), _publisher, _frameClock, _cuePointOptions);
        var reload = new DeckTrackDataReload(memory, hotCues, cuePoint, _appThread);
        var gridFollower = new DeckGridFollower(decks, library, new MarkerGridMapping(), reload, markerWrites, _logs.Create("MarkerGrid"));
        var searchPick = new SearchPick(library);
        var loader = new TrackLoader(library, decks, _decoder, _keyStore, _keyAnalyzer, _reporter, _appThread, _publisher, searchPick,
            new LoadGuard(_frameClock, _publisher, _loadOptions), new LoadUndo(_frameClock, _publisher, _loadOptions), _stemSeparator,
            _samplePool, _logs.Create("TrackLoader"), _logs.Create("Track"));
        var trackList = new TrackList(library, _appThread, _publisher, _logs.Create("TrackList"));
        var batchAnalyzers = new LibraryBatchAnalyzerFactory(_decoder, _keyStore, _keyAnalyzer, decks, library, _batchOptions, _logs, _batchScheduling);
        // One runner for the app's life, set lists on or off. Building it starts nothing.
        var analysisRunner = new LibraryAnalysisRunner(batchAnalyzers, catalog, library, _appThread, _logs.Create("LibraryAnalysis"));
        var trackListAnalysis = new TrackListAnalysisHandler(trackList, analysisRunner, _publisher, _logs.Create("TrackListAnalysis"));
        var setLists = _setListOptions is not { } setOptions ? null : new SetListStackFactory(library, catalog, analysisRunner, _sectionLayouts,
            _barFeatures, new VocalRegionsFactory(), new AutoLength(_transitionOptions), _appThread, _publisher, _time, setOptions, _logs).Create();
        var membership = new CrateMembershipCache(library);
        var rekordboxImport = _rekordboxImportOptions is not { } importOptions ? null : new RekordboxImport(library, decks, reload, membership, _appThread, _publisher,
            new RekordboxCollectionFactory(), new RekordboxTrackMatcher(importOptions),
            new TrackImportFactory(new RekordboxCueColours(), new ImportedGridFactory(importOptions), _hotCueOptions, _memoryCueOptions),
            new CrateImportFactory(), importOptions, _logs.Create("Rekordbox"));
        var autoGain = new DeckAutoGain(decks, new AutoGainLevel(_autoGainOptions), _publisher, _frameClock, _autoGainOptions);
        autoGain.Start();
        var magnalock = new MagnalockSwitch(_publisher, _magnetismOptions);
        magnalock.Start();
        var manualLoop = new ManualLoopControl(decks, snap, savedLoopBeats, _publisher, _manualLoopOptions, _logs.Create("ManualLoop"));
        return new CoreStack(decks, new PlaybackRequests(decks, hotCues, cuePoint), new MixerSession(decks, _crossfade, _publisher), library, memory, hotCues, cuePoint, loader,
            new BackspinFeel(_publisher), searchPick, trackList, trackListAnalysis,
            manualLoop, gridFollower, membership, rekordboxImport, autoGain, magnalock, setLists);
    }
}
