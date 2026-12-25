namespace Sholto.Interface.Bench.Scripts;

/// <summary>The script format's <c>wav</c> source (docs/plans/rust-engine/frozen/script-format.md, "Sources"): a file's
/// samples, interleaved stereo, the same bits as the Rust command line tool reads.</summary>
public interface IScriptWavReader
{
    float[] Read(string path);
}
