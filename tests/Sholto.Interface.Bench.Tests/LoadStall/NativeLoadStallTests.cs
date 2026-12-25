using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Tests.LoadStall;

/// <summary>Every test of <see cref="LoadStallTests"/>, with the same limits, on the Rust engine. Its sound thread is Rust's,
/// so the report's audio-thread allocation is 0 by construction: the engine's own tests are what hold it to that.</summary>
[Collection(LoadStallCollection.Name)]
public sealed class NativeLoadStallTests(LoadStallRig rig) : LoadStallTests(rig)
{
    private readonly LoadStallRig _nativeRig = rig;

    protected override LoadStallProbe Probe
    {
        get
        {
            new NativeLibraryGate().SkipWithoutIt();
            return _nativeRig.NativeProbe;
        }
    }
}
