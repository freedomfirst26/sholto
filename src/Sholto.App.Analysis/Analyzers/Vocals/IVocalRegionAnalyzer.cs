using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Appearance;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>
/// Port for <see cref="VocalRegionAnalyzer"/>. Constructor-injected into
/// <c>StemAnalysisStage</c> (runs against the vocal stem's peaks and the four decoded stems) so a
/// test/Bench harness can substitute a fake instead of running the real pass.
/// </summary>
public interface IVocalRegionAnalyzer : IAnalyzer
{
    IReadOnlyList<VocalRegion> Analyze(WaveformPeaks vocal, StemSamples stems, int channels, int sampleRate);
}
