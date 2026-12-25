namespace Sholto.Interface.Bench.Tests;

/// <summary>For tests on the Rust engine: skipped only when <c>libsholto_engine.so</c> is not there (cargo build --release,
/// in native/).</summary>
public sealed class NativeLibraryGate
{
    public void SkipWithoutIt() => Assert.SkipUnless(
        File.Exists(Path.Combine(AppContext.BaseDirectory, "libsholto_engine.so")),
        "libsholto_engine.so is not built: cargo build --release, in native/");
}
