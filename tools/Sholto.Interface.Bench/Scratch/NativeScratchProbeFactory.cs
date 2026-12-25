using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Timing;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Scratch;

/// <summary>The scratch probe over the Rust engine, every option at its default.</summary>
public sealed class NativeScratchProbeFactory(IAudioFileDecoder decoder, IAnalysisProvider analysisProvider,
    IAppThread appThread, ILogFactory logs)
{
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly IAnalysisProvider _analysisProvider = analysisProvider;
    private readonly IAppThread _appThread = appThread;
    private readonly ILogFactory _logs = logs;

    public IScratchProbe Create()
    {
        var deckFactory = new BenchDeckFactory(_decoder, new NoOpStemAnalysisStep(), _analysisProvider,
            Options.Create(new WaveformBandOptions()), _appThread, _logs, new NullKeyAnalysisStore());
        var engines = new NativeBenchEngineFactory(deckFactory, _decoder, _logs);
        var hosts = new HeadlessHostFactory(new BenchDeck(engines), deckFactory, _decoder, new NativeDeckAdvance(engines),
            _appThread, new EqualPowerCrossfade(), _logs);
        var options = Options.Create(new ScratchProbeOptions());
        return new ScratchProbe(hosts,
            new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())),
            deckFactory, new PositionRamp(), new HandScriptFactory(), new ScratchMeter(options),
            Options.Create(new ScratchOptions()), options);
    }
}
