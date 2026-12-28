using Microsoft.Extensions.Options;
using Sholto.App.Audio.Mixing;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>Builds the exporter with every unit.</summary>
public sealed class VectorExporterFactory
{
    public IVectorExporter Create()
    {
        var signals = new VectorSignals();
        var staging = new GainStagingOptions();
        var routers = new RouterFixtureFactory(Options.Create(staging));
        IVectorUnit[] units =
        [
            new SincKernelVectors(),
            new SincReadVectors(signals),
            new GrainStereoVectors(signals),
            new GrainStemVectors(signals),
            new KeyLockVectors(signals),
            new ScratchProviderVectors(signals),
            new StemProviderVectors(signals),
            new HandoverVectors(signals),
            new StageVectors(signals, routers),
            .. new EffectVectorsFactory(signals, routers).Create(),
            new LimiterVectors(signals),
            new RouterMixVectors(signals, routers),
            new RouterVectors(signals, routers, staging),
        ];
        return new VectorExporter(units, new VectorNumbers());
    }
}
