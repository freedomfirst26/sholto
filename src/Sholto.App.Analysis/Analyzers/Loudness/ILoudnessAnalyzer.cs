namespace Sholto.App.Analysis.Analyzers.Loudness;

/// <summary>Measures a track's integrated loudness (ITU-R BS.1770-4 / EBU R128: K-weighted, gated), in LUFS. A port so
/// a test or Bench harness can substitute a fake for the per-sample pass.</summary>
public interface ILoudnessAnalyzer : IAnalyzer
{
    /// <summary>Integrated loudness of interleaved float samples, in LUFS; null when the whole track is below the
    /// absolute gate (silence), so there is nothing to level.</summary>
    double? Measure(float[] samples, int channels, int sampleRate);
}
