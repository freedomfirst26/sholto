using Microsoft.Extensions.Options;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.TimeStretch;
using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Audio.Decks;

/// <summary>
/// Default <see cref="IDeckFactory"/>. Composed once in App.axaml.cs, holding
/// the decoder, stem analysis stage, reporter, analysis provider
/// and the two persistence-cache ports shared by both decks. Every
/// <see cref="Create"/> call returns a Deck with all of it already wired —
/// never a Deck a caller has to come back and finish, because every one of
/// these is now a <see cref="Deck"/> CONSTRUCTOR parameter: <c>new Deck(...)</c>
/// with any of them missing simply does not compile.
///
/// The DB — and the real, SQLite-backed <c>AnalysisProvider</c> tier,
/// <c>SqliteKeyAnalysisStore</c> and <c>SqliteGridAdjustmentStore</c> built from it —
/// does not exist yet when this factory builds both decks: the window paints
/// its first frame before App.axaml.cs's InitializeServices opens it. Rather
/// than closing over nullable fields (the previous, half-fixed shape), the
/// three DB-backed collaborators below are each a deferred store
/// (<see cref="DeferredBasicAnalysisStore"/>, <see cref="DeferredKeyAnalysisStore"/>,
/// <see cref="DeferredGridAdjustmentStore"/>): every Deck gets a real, non-null
/// collaborator immediately; each store awaits the open task and then forwards
/// (a DB that failed to open means no persistence), so already-constructed decks need no attach step and nothing on
/// Deck itself is ever mutated.
/// </summary>
public sealed class DeckFactory(
    IAudioFileDecoder decoder,
    IStemStage stemStage,
    IAnalysisReporter reporter,
    IAnalysisProvider analysisProvider,
    IKeyAnalysisStore keyStore,
    IVocalRegionEditStore vocalEdits,
    IGridAdjustmentStore gridStore,
    IKeyAnalyzer keyAnalyzer,
    IBeatgridFactory beatgrids,
    IDeckPlaybackFactory playbacks,
    IAppThread appThread,
    IOptions<LoopOptions> loopOptions,
    IOptions<KeyLockOptions> keyLockOptions,
    IOptions<StemMixtureOptions> stemMixtureOptions,
    ILogFactory logs) : IDeckFactory
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IStemStage _stemStage = stemStage;
    private readonly IAnalysisReporter _reporter = reporter;
    private readonly IAnalysisProvider _analysisProvider = analysisProvider;
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly IVocalRegionEditStore _vocalEdits = vocalEdits;
    private readonly IGridAdjustmentStore _gridStore = gridStore;
    private readonly IKeyAnalyzer _keyAnalyzer = keyAnalyzer;
    private readonly IBeatgridFactory _beatgrids = beatgrids;
    private readonly IDeckPlaybackFactory _playbacks = playbacks;
    // Which deck the next Create builds.
    private int _created;
    private readonly IAppThread _appThread = appThread;
    private readonly IOptions<LoopOptions> _loopOptions = loopOptions;
    private readonly IOptions<KeyLockOptions> _keyLockOptions = keyLockOptions;
    private readonly ILogFactory _logs = logs;
    private readonly IStemMixtureBalancer _stemMixture =
        new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(stemMixtureOptions), logs.Create("Deck"));

    private readonly IDeckScratchFactory _scratches = new DeckScratchFactory();
    private readonly IStemsStatusFactory _stemsStatus = new StemsStatusFactory();

    public IDeckPorts Create() => new DeckPorts(new Deck(_decoder, _stemStage, _reporter, _analysisProvider, _keyStore, _vocalEdits, _gridStore, _keyAnalyzer, _beatgrids, _playbacks.Create(_created++), _appThread, _loopOptions, _keyLockOptions, _scratches, _stemsStatus, _stemMixture, _logs.Create("Deck")));
}
