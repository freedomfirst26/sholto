using Sholto.App.Analysis.Analyzers;
using Sholto.App.Audio.Decoding;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Scratch;

namespace Sholto.Interface.Bench.Tests.Scratch;

/// <summary>Every test of <see cref="ScratchWindSmoothnessTests"/>, with the same limits, on the Rust engine.</summary>
public sealed class NativeScratchWindSmoothnessTests : ScratchWindSmoothnessTests
{
    protected override IScratchProbe CreateProbe()
    {
        new NativeLibraryGate().SkipWithoutIt();
        return new NativeScratchProbeFactory(new AudioFileDecoder([]),
            new AnalysisProvider((_, _) => throw new NotSupportedException("not used")),
            new ImmediateAppThread(), new RecordingLogFactory()).Create();
    }
}
