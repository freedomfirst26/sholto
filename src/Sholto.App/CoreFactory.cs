using Sholto.App.Analysis.Samples;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio;
using Sholto.App.Audio.BatchAnalysis;
using Sholto.App.Dsp;
using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.App.Library.Rekordbox;
using Sholto.Data;
using Sholto.App.Decks;
using Sholto.App.Decks.HotCues;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Loading;
using Sholto.App.Mixer;
using Sholto.App.Performance;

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
    BatchScheduling? batchScheduling = null,
    IPlaybackActivityReporter? playbackReporter = null,
    IOptions<ManualLoopOptions>? manualLoopOptions = null,
    IOptions<MemoryCueOptions>? memoryCueOptions = null,
    IOptions<RekordboxImportOptions>? rekordboxImportOptions = null,
    IOptions<AutoGainOptions>? autoGainOptions = null,
    ISampleBufferPool? samplePool = null) : ICoreFactory
{
    // Track loads decode into these reused arrays; null keeps a private pool at the default size.
    private readonly ISampleBufferPool _samplePool = samplePool ?? new SampleBufferPool(Options.Create(new SampleBufferPoolOptions()));
    // Auto gain's target and limits; null takes AutoGainOptions' defaults.
    private readonly IOptions<AutoGainOptions> _autoGainOptions = autoGainOptions ?? Options.Create(new AutoGainOptions());
    // Settings ▸ Import rekordbox library…; null takes RekordboxImportOptions' defaults.
    private readonly IOptions<RekordboxImportOptions> _rekordboxImportOptions = rekordboxImportOptions ?? Options.Create(new RekordboxImportOptions());
    // MEMORY, CUE/LOOP CALL and DELETE; null takes MemoryCueOptions' defaults.
    private readonly IOptions<MemoryCueOptions> _memoryCueOptions = memoryCueOptions ?? Options.Create(new MemoryCueOptions());
    // LOOP IN / OUT and the edge adjust; null takes ManualLoopOptions' defaults.
    private readonly IOptions<ManualLoopOptions> _manualLoopOptions = manualLoopOptions ?? Options.Create(new ManualLoopOptions());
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
        var memory = new DeckMemory(decks, library, _appThread, _publisher, snap, savedLoopBeats, _memoryCueOptions, _logs.Create("Memory"));
        var activeLoop = new ActiveLoopArming(decks, memory, savedLoopBeats, _frameClock);
        var hotCues = new DeckHotCues(decks, library, _appThread, _publisher, _hotCueOptions, new CueSectionStyle(_hotCueOptions), _logs.Create("HotCue"));
        var cuePoint = new DeckCuePoint(decks, library, _appThread, _publisher, _frameClock, _cuePointOptions, _logs.Create("CuePoint"));
        var gridFollower = new DeckGridFollower(
            decks, library, new MarkerGridMapping(), memory, hotCues, cuePoint, _appThread, _logs.Create("MarkerGrid"));
        var searchPick = new SearchPick(library);
        var loader = new TrackLoader(library, decks, _decoder, _keyStore, _keyAnalyzer, _reporter, _appThread, _publisher, searchPick,
            new LoadGuard(_frameClock, _publisher, _loadOptions), new LoadUndo(_frameClock, _publisher, _loadOptions), _stemSeparator,
            _samplePool, _logs.Create("TrackLoader"), _logs.Create("Track"));
        var trackList = new TrackList(library, _appThread, _publisher, _logs.Create("TrackList"));
        var trackListAnalysis = new TrackListAnalysisHandler(trackList, catalog, library,
            new LibraryBatchAnalyzerFactory(_decoder, _keyStore, _keyAnalyzer, decks, library, _batchOptions, _logs, _batchScheduling), _appThread, _publisher,
            _logs.Create("TrackListAnalysis"));
        var membership = new CrateMembershipCache(library);
        var rekordboxImport = new RekordboxImport(library, decks, memory, hotCues, cuePoint, membership, _appThread, _publisher,
            new RekordboxCollectionFactory(), new RekordboxTrackMatcher(_rekordboxImportOptions),
            new TrackImportFactory(new RekordboxCueColours(), new ImportedGridFactory(_rekordboxImportOptions), _hotCueOptions, _memoryCueOptions),
            new CrateImportFactory(), _rekordboxImportOptions, _logs.Create("Rekordbox"));
        var autoGain = new DeckAutoGain(decks, new AutoGainLevel(_autoGainOptions), _publisher, _autoGainOptions);
        autoGain.Start();
        var manualLoop = new ManualLoopControl(decks, snap, _publisher, _manualLoopOptions, _logs.Create("ManualLoop"));
        return new CoreStack(decks, new PlaybackRequests(decks, hotCues, cuePoint), new MixerSession(decks, _crossfade, _publisher), library, memory, hotCues, cuePoint, loader,
            new BackspinFeel(_publisher), searchPick, trackList, trackListAnalysis,
            manualLoop, activeLoop, gridFollower, membership, rekordboxImport, autoGain);
    }
}
