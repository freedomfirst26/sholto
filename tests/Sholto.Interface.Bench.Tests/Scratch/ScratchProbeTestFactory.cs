using Microsoft.Extensions.Options;
using Sholto.App;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Audio;
using Sholto.App.Dsp;
using Sholto.Data;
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
        var deckFactory = new BenchDeckFactory(
            decoder,
            new NoOpStemAnalysisStep(),
            new AnalysisProvider((_, _) => throw new NotSupportedException("not used")),
            Options.Create(new WaveformBandOptions()),
            appThread, new RecordingLogFactory());
        var hosts = new HeadlessHostFactory(new BenchDeck(deckFactory), deckFactory, decoder, new DeckAdvance(deckFactory),
            appThread, new EqualPowerCrossfade(), new RecordingLogFactory());
        return new ScratchProbe(hosts, new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())), deckFactory,
            new PositionRamp(), Options.Create(new ScratchOptions()), Options.Create(new ScratchProbeOptions()));
    }
}
