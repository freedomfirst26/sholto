using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Tempo;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class SincKernelVectors : IVectorUnit
{
    public string Name => "sinc-kernel";

    public void Export(VectorUnitWriter writer)
    {
        Case(writer, "default", new VarispeedOptions());
        Case(writer, "small", new VarispeedOptions { SincTaps = 16, SincPhases = 64, SincCutoff = 0.7, SincKaiserBeta = 6 });
        // Both counts need rounding up: taps to a multiple of 8, phases to at least 16.
        Case(writer, "rounded", new VarispeedOptions { SincTaps = 10, SincPhases = 5, SincCutoff = 1.5, SincKaiserBeta = -1 });
    }

    private void Case(VectorUnitWriter writer, string name, VarispeedOptions options)
    {
        var n = writer.Numbers;
        var one = writer.Case(name, new JsonObject
        {
            ["sincTaps"] = options.SincTaps,
            ["sincPhases"] = options.SincPhases,
            ["sincCutoff"] = n.Of(options.SincCutoff),
            ["sincKaiserBeta"] = n.Of(options.SincKaiserBeta),
        });
        var kernel = new SincKernel(Options.Create(options));
        var step = one.Step("tables");
        step["taps"] = kernel.Taps;
        step["phases"] = kernel.Phases;
        step["rows"] = one.Slice(kernel.Rows);
        step["rowDeltas"] = one.Slice(kernel.RowDeltas);
        step["fine"] = one.Slice(kernel.Fine);
    }
}
