namespace Sholto.Interface.Bench.Tests;

/// <summary>For tests on the sound engine: without <c>libsholto_engine.so</c> they fail, not skip.</summary>
public sealed class NativeLibraryGate
{
    public void SkipWithoutIt() => Assert.True(
        File.Exists(Path.Combine(AppContext.BaseDirectory, "libsholto_engine.so")),
        "libsholto_engine.so is missing from the test's output");
}
