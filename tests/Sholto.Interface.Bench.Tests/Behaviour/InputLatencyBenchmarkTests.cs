using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Dsp;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Model;
using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Tests.Behaviour;

/// <summary><c>latency</c> runs both of its paths. It times the controller's way to the app, so it has no
/// limit of its own.</summary>
public sealed class InputLatencyBenchmarkTests
{
    private const int Events = 10_000;

    [Fact]
    [Trait("Category", "Timing")]
    public void Both_paths_are_measured()
    {
        new NativeLibraryGate().SkipWithoutIt();
        var appThread = new ImmediateAppThread();
        var decoder = new AudioFileDecoder([]);
        var logs = new RecordingLogFactory();
        var deckFactory = new BenchDeckFactory(decoder, new NoOpStemAnalysisStep(),
            new AnalysisProvider((_, _) => throw new NotSupportedException("not used")),
            Options.Create(new WaveformBandOptions()), appThread, logs, new NullKeyAnalysisStore());
        var engines = new NativeBenchEngineFactory(deckFactory, logs);
        var benchDeck = new BenchDeck(engines, decoder);
        var advance = new NativeDeckAdvance(engines);
        var host = new HeadlessHostFactory(benchDeck, deckFactory, decoder, advance, appThread, new EqualPowerCrossfade(), logs)
            .Create();
        var ledBus = new DataBus(new BenchHandlerFailureSink());
        var surface = new ScriptedControlSurface();
        var feedback = new ControllerFeedback(surface, ledBus, new LoopLightBlinker(surface, new ManualFrameClock()));

        var result = new InputLatencyBenchmark(host, ledBus, feedback).Run();

        Assert.Equal(Events, result.Events);
        Assert.Equal(Events, result.Next!.Events);
    }
}
