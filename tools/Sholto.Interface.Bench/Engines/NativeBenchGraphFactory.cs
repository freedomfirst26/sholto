using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using Sholto.App.Memory;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.LoadStall;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The graph over the Rust engine, composed as <c>Program</c> composes the C# one.</summary>
public sealed class NativeBenchGraphFactory(IAudioFileDecoder decoder, IAnalysisProvider analysisProvider,
    IAppThread appThread, ICrossfadeCurve crossfade, ILogFactory logs, TextWriter output) : IBenchGraphFactory
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IAnalysisProvider _analysisProvider = analysisProvider;
    private readonly IAppThread _appThread = appThread;
    private readonly ICrossfadeCurve _crossfade = crossfade;
    private readonly ILogFactory _logs = logs;
    private readonly TextWriter _output = output;

    public BenchGraph Create()
    {
        var stemStep = new NoOpStemAnalysisStep();
        var deckFactory = new BenchDeckFactory(_decoder, stemStep, _analysisProvider, Options.Create(new WaveformBandOptions()),
            _appThread, _logs, new NullKeyAnalysisStore());
        var engines = new NativeBenchEngineFactory(deckFactory, _decoder, _logs);
        var benchDeck = new BenchDeck(engines);
        var routers = new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions()));
        var headlessHost = new HeadlessHostFactory(benchDeck, deckFactory, _decoder, new NativeDeckAdvance(engines), _appThread,
            _crossfade, _logs).Create();

        var ledBus = new DataBus(new BenchHandlerFailureSink());
        var ledSurface = new ScriptedControlSurface();
        var ledFeedback = new ControllerFeedback(ledSurface, ledBus, new LoopLightBlinker(ledSurface, new ManualFrameClock()));

        var loadStallOptions = new LoadStallOptions();
        var samplePool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var loadStallDecks = new BenchDeckFactory(_decoder, stemStep, _analysisProvider, Options.Create(new WaveformBandOptions()),
            _appThread, _logs, new PreparedKeyAnalysisStore());
        var loadStall = new LoadStallCommand(
            new LoadStallProbe(
                new BenchDeck(new NativeBenchEngineFactory(loadStallDecks, _decoder, _logs)),
                _decoder, new StemDecoder(_decoder, new PoolBackgroundWork(), samplePool, new StemManifestFile()),
                new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(Options.Create(new StemMixtureOptions())), _logs.Create("Deck")),
                routers,
                new PlayingDecksGcLatencyFactory(new GcLatencyPolicy(), new NoGcLatencyPolicy()), new PacedAudioThreadFactory(),
                new GcMeter(), samplePool, Options.Create(loadStallOptions)),
            new LoadStallFixtureFactory(),
            new LoadStallFixtureWriter(new SyntheticTrackWriter(), new StemManifestFile()),
            loadStallOptions, _output);

        return new BenchGraph(benchDeck, new OfflineRenderer(benchDeck, _crossfade, routers), headlessHost,
            new InputLatencyBenchmark(headlessHost, ledBus, ledFeedback), loadStall);
    }
}
