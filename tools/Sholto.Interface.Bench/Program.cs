using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Loudness;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Timing;
using Sholto.App.BeatTracking;
using Sholto.App.GpuPack;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.App.Lifecycle;
using Sholto.App.Memory;
using Sholto.App.Performance;
using Sholto.App.Storage.Analysis;
using Sholto.App.Storage.Database;
using Sholto.App.Storage.Labelled;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.AutoGain;
using Sholto.Interface.Bench.Beats;
using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Channels;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.LoadStall;
using Sholto.Interface.Bench.Phrases;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Bench.Scratch;
using Sholto.Interface.Bench.Scripts;
using Sholto.Interface.Bench.Sound;
using Sholto.Interface.Bench.Stems;
using Sholto.Interface.Bench.Vectors;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Bench;

/// <summary>
/// Entry point and composition root of the headless interface. <c>Main</c> is the one static (forced
/// by the runtime); it builds each collaborator exactly once, hands them to <see cref="BenchCli"/> and
/// runs it. All command logic lives in <see cref="BenchCli"/>. No UI toolkit and no MainUI: the graph is
/// the headless core over an immediate app thread and a manual frame clock.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        // Real MP3/WAV decode (resampled to 48 kHz): Deck.LoadStreaming falls back to it for files whose
        // rate differs from the engine's, which the streaming provider cannot resample. No ffmpeg/FLAC.
        var naudioDecoding = new NAudioDecoding();
        var decoder = new AudioFileDecoder([new Mp3DecodeStrategy(naudioDecoding), new WavDecodeStrategy(naudioDecoding)]);
        var stemStep = new NoOpStemAnalysisStep();
        var analysisProvider = new AnalysisProvider(
            compute: (_, _) => throw new NotSupportedException(
                "Sholto.Interface.Bench renders via Deck.LoadStreaming, which never reaches AnalysisProvider."));
        var appThread = new ImmediateAppThread();
        // The one console log factory: every logging collaborator below gets it.
        var logs = new ConsoleLogFactory(Console.Out);
        var deckFactory = new BenchDeckFactory(decoder, stemStep, analysisProvider, Options.Create(new WaveformBandOptions()), appThread, logs,
            new NullKeyAnalysisStore());
        var benchDeck = new BenchDeck(deckFactory);
        var crossfade = new EqualPowerCrossfade();
        var deckAdvance = new DeckAdvance(deckFactory);

        var headlessHost = new HeadlessHostFactory(benchDeck, deckFactory, decoder, deckAdvance, appThread, crossfade, logs).Create();
        var ledBus = new DataBus(new BenchHandlerFailureSink());
        var ledSurface = new ScriptedControlSurface();
        var ledFeedback = new ControllerFeedback(ledSurface, ledBus, new LoopLightBlinker(ledSurface, new ManualFrameClock()));

        // The GPU pack folder is the one sholto-setup installs to and the stems worker reads (SHOLTO_GPU_DIR overrides it).
        var gpuPack = new GpuPackFolderFactory().Create();
        // The beats command decodes like the app does (ffmpeg first) and runs the built-in beat tracker on idle-free threads.
        var beatOptions = Options.Create(new BeatTrackerOptions());
        var beatTracking = new BeatAnalyzerFactory(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, gpuPack).Create(
            beatOptions, new DetectedBeatsFactory(new BeatTempoFitter(Options.Create(new BeatFitOptions()))), new BatchRunContext(), new PoolBackgroundWork());
        var beatDecoder = new AudioFileDecoder([new FallbackDecodeStrategy(new FfmpegDecodeStrategy("ffmpeg"), new Mp3DecodeStrategy(naudioDecoding)), new WavDecodeStrategy(naudioDecoding), new FfmpegDecodeStrategy("ffmpeg")]);

        // The phrases command runs the real phrase-section analyser directly, over a library opened read-only.
        var phraseOptions = new PhraseSectionOptions();
        var phraseAnalyzer = new PhraseSectionAnalyzer(
            new BarFeatureExtractor(phraseOptions), new PhraseSectionLabeler(phraseOptions), phraseOptions);
        var metricsOptions = Options.Create(new PhraseMetricsOptions());
        var matcher = new PhraseBoundaryMatcher();
        var phrases = new PhrasesCommand(
            new LabelledTrackReader(new BasicAnalysisSerializer(), new LibraryLocation()),
            new AdjustedAnalysisFactory(),
            phraseAnalyzer,
            new PhraseTrackResultFactory(matcher, metricsOptions),
            new PhraseMetricsCalculator(matcher, metricsOptions),
            new PhraseReportFormatter(metricsOptions),
            Console.Out);

        var routers = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions()));
        var offlineRenderer = new OfflineRenderer(benchDeck, crossfade, routers);
        var soundMeter = new FfmpegSoundMeter();
        // The auto gain proof decodes like the beats command (ffmpeg first) so FLAC and friends work too.
        var autoGain = new AutoGainCommand(
            beatDecoder, new LoudnessAnalyzer(),
            new AutoGainLevel(Options.Create(new AutoGainOptions())), benchDeck, offlineRenderer, soundMeter, Console.Out);

        // The load-stall scenario: deck 1 plays in real time while deck 2 loads a long track and its stems, as the app does.
        var loadStallOptions = new LoadStallOptions();
        var samplePool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var loadStall = new LoadStallCommand(
            new LoadStallProbe(
                new BenchDeck(new BenchDeckFactory(decoder, stemStep, analysisProvider, Options.Create(new WaveformBandOptions()), appThread,
                    logs, new PreparedKeyAnalysisStore())),
                decoder, new StemDecoder(decoder, new PoolBackgroundWork(), samplePool, new StemManifestFile()),
                new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(Options.Create(new StemMixtureOptions())), logs.Create("Deck")),
                routers,
                new PlayingDecksGcLatencyFactory(new GcLatencyPolicy(), new NoGcLatencyPolicy()), new PacedAudioThreadFactory(),
                new GcMeter(), samplePool, Options.Create(loadStallOptions)),
            new LoadStallFixtureFactory(),
            new LoadStallFixtureWriter(new SyntheticTrackWriter(), new StemManifestFile()),
            loadStallOptions, Console.Out);

        var probeOptions = Options.Create(new ScratchProbeOptions());
        var scratchProbe = new ScratchProbe(new HeadlessHostFactory(benchDeck, deckFactory, decoder, deckAdvance, appThread, crossfade, logs),
            routers, deckFactory, new PositionRamp(), new HandScriptFactory(), new ScratchMeter(probeOptions),
            Options.Create(new ScratchOptions()), probeOptions);

        var engineArgument = new EngineArgument();

        return new BenchCli(
            new ScenarioFactory(),
            offlineRenderer,
            soundMeter,
            benchDeck,
            deckAdvance,
            headlessHost,
            crossfade,
            new InputLatencyBenchmark(headlessHost, ledBus, ledFeedback),
            new BeatsCommand(beatDecoder, beatTracking.Analyzer),
            new StemsCommand(),
            phrases,
            new ChannelTestCommand(new ChannelTestArgumentsFactory(), new MiniAudioPlaybackEngineFactory(), new PlaybackDevicePicker(),
                new SingleChannelToneFactory(), Console.Out),
            autoGain,
            loadStall,
            new ExportVectorsCommand(new VectorExporterFactory().Create(), Console.Out),
            new PlayScriptCommandFactory(logs).Create(Console.Out),
            new Soak.SoakCommandFactory(logs).Create(Console.Out),
            new ScratchCommand(scratchProbe,
                new NativeScratchProbeFactory(decoder, analysisProvider, appThread, logs).Create,
                engineArgument, Console.Out),
            new NativeBenchGraphFactory(decoder, analysisProvider, appThread, crossfade, logs, Console.Out),
            engineArgument).Run(args);
    }
}
