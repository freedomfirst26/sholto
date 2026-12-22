using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.BeatFx;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Scratch;

namespace Sholto.Interface.Bench.Tests.Scratch;

/// <summary>Builds the <see cref="IScratchProbe"/> the scratch-smoothness tests run: the headless graph of
/// <see cref="Headless.HeadlessTestHostFactory"/>, the real output router, default platter options.</summary>
public sealed class ScratchProbeTestFactory
{
    public IScratchProbe Create()
    {
        var appThread = new ImmediateAppThread();
        var decoder = new AudioFileDecoder([]);
        var beatFxCatalog = new BeatFxCatalog();
        var deckFactory = new BenchDeckFactory(
            decoder,
            new NoOpStemAnalysisStep(),
            new AnalysisProvider((_, _) => throw new NotSupportedException("not used")),
            Options.Create(new WaveformBandOptions()),
            appThread, new RecordingLogFactory(), new NullKeyAnalysisStore(), beatFxCatalog);
        var hosts = new HeadlessHostFactory(new BenchDeck(deckFactory), deckFactory, decoder, new DeckAdvance(deckFactory),
            appThread, new EqualPowerCrossfade(), new RecordingLogFactory(), beatFxCatalog);
        var probeOptions = Options.Create(new ScratchProbeOptions());
        return new ScratchProbe(hosts, new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())), deckFactory,
            new PositionRamp(), new HandScriptFactory(), new ScratchMeter(probeOptions), Options.Create(new ScratchOptions()), probeOptions);
    }
}
