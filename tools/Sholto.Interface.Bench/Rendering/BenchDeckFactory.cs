using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Playback;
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

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// Bench's <see cref="IDeckFactory"/>: the same no-op collaborators
/// <see cref="BenchDeck"/> always used, just built through the port instead
/// of a hand-rolled <c>new Deck(...)</c> — so Bench substitutes a factory
/// rather than duplicating Deck-construction knowledge that now lives in
/// <see cref="DeckFactory"/>.
///
/// Analysis is never part of what this harness renders or measures, so an empty provider and the shared
/// null-object caches are all a deck needs: the analysis a load starts fails there, and is logged.
/// </summary>
/// <param name="decoder">The no-op decoder every deck is built with.</param>
/// <param name="stemStep">The no-op stem analysis step inside every deck's StemAnalysisStage.</param>
/// <param name="analysisProvider">The empty analysis provider every deck is built with.</param>
/// <param name="waveformBands">The waveform band options the peak analyzer is built with.</param>
/// <param name="appThread">The app thread every deck marshals onto.</param>
/// <param name="logs">The log factory every deck's diagnostics go through.</param>
public sealed class BenchDeckFactory(IAudioFileDecoder decoder, IStemAnalysisStep stemStep, IAnalysisProvider analysisProvider,
    IOptions<WaveformBandOptions> waveformBands, IAppThread appThread, ILogFactory logs, IKeyAnalysisStore keyStore)
    : IBenchDeckFactory
{
    private readonly IKeyAnalysisStore _keyStore = keyStore;
    private readonly ILogFactory _logs = logs;
    private readonly BeatgridFactory _beatgrids = new();
    // Every deck starts with Key lock at its default (on), as SholtoOptions registers it.
    private readonly IOptions<KeyLockOptions> _keyLock = Options.Create(new KeyLockOptions());

    /// <summary>The format every Bench deck plays: 48 kHz stereo, the engine's.</summary>
    public BenchFormat DeckFormat { get; } = new(AudioFileDecoder.TargetSampleRate, 2);

    public Deck CreateDeck(IDeckPlayback playback) => new(
        decoder,
        // stemStep.IsAvailable is false (NoOpStemAnalysisStep), the same path a stem worker-less machine takes.
        new StemAnalysisStage(
            stemStep,
            new StemDecoder(decoder, new PoolBackgroundWork(), new BufferPool<float>(Options.Create(new BufferPoolOptions())), new StemManifestFile()),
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
        playback: playback,
        appThread: appThread,
        loopOptions: Options.Create(new LoopOptions()),
        keyLockOptions: _keyLock,
        scratches: new DeckScratchFactory(),
        stemsStatus: new StemsStatusFactory(),
        stemMixture: new StemMixtureBalancer(),
        log: _logs.Create("Deck"));
}
