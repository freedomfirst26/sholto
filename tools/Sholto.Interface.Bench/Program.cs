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
        // Real MP3/WAV decode, resampled to 48 kHz, the engine's rate. No ffmpeg/FLAC.
        var naudioDecoding = new NAudioDecoding();
        var decoder = new AudioFileDecoder([new Mp3DecodeStrategy(naudioDecoding), new WavDecodeStrategy(naudioDecoding)]);
        var analysisProvider = new AnalysisProvider(
            compute: (_, _) => throw new NotSupportedException(
                "Sholto.Interface.Bench does no beat analysis on the tracks it plays."));
        var appThread = new ImmediateAppThread();
        // The one console log factory: every logging collaborator below gets it.
        var logs = new ConsoleLogFactory(Console.Out);
        var crossfade = new EqualPowerCrossfade();
        var graph = new NativeBenchGraphFactory(decoder, analysisProvider, appThread, crossfade, logs, Console.Out).Create();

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

        var soundMeter = new FfmpegSoundMeter();
        // The auto gain proof decodes like the beats command (ffmpeg first) so FLAC and friends work too.
        var autoGain = new AutoGainCommand(
            beatDecoder, new LoudnessAnalyzer(),
            new AutoGainLevel(Options.Create(new AutoGainOptions())), graph.BenchDeck, graph.Renderer, soundMeter, Console.Out);

        return new BenchCli(
            new ScenarioFactory(),
            soundMeter,
            graph,
            crossfade,
            new BeatsCommand(beatDecoder, beatTracking.Analyzer),
            new StemsCommand(),
            phrases,
            autoGain,
            new Soak.SoakCommandFactory(logs).Create(Console.Out),
            new ScratchCommand(new NativeScratchProbeFactory(decoder, analysisProvider, appThread, logs).Create(), Console.Out),
            decoder).Run(args);
    }
}
