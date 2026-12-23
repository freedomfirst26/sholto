using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Stems;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stores;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Processing;
using Sholto.App.Audio;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Audio.BeatFx;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// Bench's <see cref="IDeckFactory"/>: the same no-op collaborators
/// <see cref="BenchDeck"/> always used, just built through the port instead
/// of a hand-rolled <c>new Deck(...)</c> — so Bench substitutes a factory
/// rather than duplicating Deck-construction knowledge that now lives in
/// <see cref="DeckFactory"/>.
///
/// Deck's analysis-provider/reporter/cache hooks are now constructor
/// parameters (no half-built Deck is possible any more — see
/// <see cref="DeckFactory"/>'s doc comment), so Bench must supply real,
/// never-null objects here too. It still deliberately does NOT wire them up
/// to anything real: Bench always loads via <c>Deck.LoadStreaming</c>, whose
/// background analysis kick-off decodes through <see cref="NoOpAudioFileDecoder"/>
/// first and always throws there (caught and logged, not thrown further — see
/// <see cref="NoOpAudioFileDecoder"/>'s doc), so <see cref="Deck.AnalysisProvider"/> and
/// the caches are never actually reached. Analysis was never part of what
/// this harness renders or measures, so an empty/no-op provider and the
/// shared null-object caches are all it needs.
/// </summary>
/// <param name="decoder">The no-op decoder every deck is built with.</param>
/// <param name="stemStep">The no-op stem analysis step inside every deck's StemAnalysisStage.</param>
/// <param name="analysisProvider">The empty analysis provider every deck is built with.</param>
/// <param name="waveformBands">The waveform band options the peak analyzer is built with.</param>
/// <param name="appThread">The app thread every deck marshals onto.</param>
/// <param name="logs">The log factory every deck's diagnostics go through.</param>
public sealed class BenchDeckFactory(IAudioFileDecoder decoder, IStemAnalysisStep stemStep, IAnalysisProvider analysisProvider,
    IOptions<WaveformBandOptions> waveformBands, IAppThread appThread, ILogFactory logs, IKeyAnalysisStore keyStore,
    IBeatFxCatalog beatFxCatalog)
    : IBenchDeckFactory
{
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly IBeatFxCatalog _beatFxCatalog = beatFxCatalog;
    private readonly ILogFactory _logs = logs;
    private readonly BeatgridFactory _beatgrids = new();
    // Providers stretch at the default KeyLockOptions (each gets its own stretcher), and every deck
    // starts with Key lock at its default (on), as SholtoOptions registers it.
    private readonly PlaybackProviderFactory _playbackProviders = new(Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()),
        new KeyLockStretcherFactory(Options.Create(new KeyLockOptions())), Options.Create(new KeyLockOptions()));
    private readonly IOptions<StemBalanceOptions> _stemBalance = Options.Create(new StemBalanceOptions());
    private readonly IOptions<KeyLockOptions> _keyLock = Options.Create(new KeyLockOptions());

    // The Beat FX rack's sound at its defaults, as SholtoOptions registers them.
    private readonly IOptions<BeatFxRackOptions> _beatFxRack = Options.Create(new BeatFxRackOptions());

    /// <summary>The format every Bench deck is attached with: 48 kHz stereo F32,
    /// the same deck format <see cref="AudioEngine"/> uses.</summary>
    public AudioFormat DeckFormat { get; } = new()
    {
        SampleRate = AudioFileDecoder.TargetSampleRate,
        Channels = 2,
        Format = SampleFormat.F32,
    };

    // Real instances, same reasoning as WaveformPeakAnalyzer just below: these
    // are pure compute (no subprocess/DB), so Bench doesn't need a fake, just
    // an object to satisfy the now constructor-injected ports (pass 3v,
    // 2026-09-12) — Deck.LoadStreaming's background analysis kick-off never
    // reaches them either (see class doc above), so what's passed here never
    // actually runs.
    public IDeckPorts Create() => new DeckPorts(CreateDeck());

    /// <summary>The concrete Deck, for Bench (a composition root) which needs internals and AttachEngine.</summary>
    public Deck CreateDeck() => new(
        decoder,
        // stemStep.IsAvailable is false (NoOpStemAnalysisStep), the same path a
        // stem worker-less machine takes. Never reached anyway: Deck.LoadStreaming's
        // background analysis kick-off decodes through NoOpAudioFileDecoder first,
        // which always throws (see class doc above).
        new StemAnalysisStage(
            stemStep,
            new StemDecoder(decoder, new PoolBackgroundWork(), new BufferPool<float>(Options.Create(new BufferPoolOptions())),
                new StemSetManifestReader()),
            new WaveformPeakAnalyzer(new WaveformBandSplitterFactory(new BiquadFactory(), waveformBands)),
            new VocalRegionAnalyzer(Options.Create(new VocalRegionOptions()), new VocalRegionMeter(Options.Create(new VocalRegionOptions())), _logs.Create("Deck")),
            new AnalysisReporter(Array.Empty<string>()),
            new FixedStemDevice(StemDevice.Cpu),
            new SemaphoreStemGate()),
        reporter: new AnalysisReporter(Array.Empty<string>()),
        analysisProvider: analysisProvider,
        keyStore: _keyStore,
        vocalEdits: new NullVocalRegionEditStore(),
        gridStore: new NullGridAdjustmentStore(),
        keyAnalyzer: new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())),
        beatgrids: _beatgrids,
        // The same effect chain the real app composes (SholtoStackFactory), so Bench renders through identical
        // trim -> EQ -> pad FX -> Beat FX rack -> COLOR filter, the rack built from the injected catalogue.
        effectFactories: new DeckEffectFactory(new TempoMath(), Options.Create(new TrimOptions()), Options.Create(new EffectDriveOptions()), _beatFxCatalog, _beatFxRack).DeckChain,
        playbackProviders: _playbackProviders,
        appThread: appThread,
        loopOptions: Options.Create(new LoopOptions()),
        keyLockOptions: _keyLock,
        scratches: new DeckScratchFactory(),
        stemsStatus: new StemsStatusFactory(),
        stemMixture: new StemMixtureBalancer(new StemAgreementMeter(_stemBalance), _stemBalance, _logs.Create("Stems")),
        log: _logs.Create("Deck"));
}
