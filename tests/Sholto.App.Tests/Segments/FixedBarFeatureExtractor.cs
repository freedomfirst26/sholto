using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Segments;

/// <summary>An extractor that ignores the audio and answers fixed bar features, so an analyser test decides
/// the features exactly.</summary>
internal sealed class FixedBarFeatureExtractor(BarFeatures features) : IBarFeatureExtractor
{
    private readonly BarFeatures _features = features;

    public BarFeatures Extract(WaveformPeaks peaks, Beatgrid grid, int sampleRate) => _features;
}
