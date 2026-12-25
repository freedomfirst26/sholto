namespace Sholto.Interface.Bench.Scripts;

/// <summary>The script format's signal generators (docs/plans/rust-engine/frozen/script-format.md, "Sources"). All return
/// interleaved stereo, the same bits as the Rust command line tool makes.</summary>
public interface IScriptSignals
{
    float[] Tones(uint seed, int frames, IReadOnlyList<ScriptPartial> partials, float noise);

    float[] Noise(uint seed, int frames, float amp);

    float[] Clicks(double bpm, int frames, float amp);

    float[] Silence(int frames);
}
