using Sholto.App.Analysis.Stems;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>Measures one candidate vocal region against the four stems, to tell real vocals from bleed and noise.</summary>
public interface IVocalRegionMeter : IAnalyzer
{
    VocalRegionMeasure Measure(StemSamples stems, int channels, int sampleRate, VocalRegion region);
}
