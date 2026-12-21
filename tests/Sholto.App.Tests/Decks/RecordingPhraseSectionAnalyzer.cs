using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>A phrase analyzer that records the style of each call and finds nothing, so a test can see what
/// <see cref="Sholto.App.Decks.SectionLayoutFactory"/> hands it.</summary>
internal sealed class RecordingPhraseSectionAnalyzer : IPhraseSectionAnalyzer
{
    private readonly List<PhraseStyle> _styles = [];

    /// <summary>Every style passed to <see cref="Analyze"/>, in call order.</summary>
    public IReadOnlyList<PhraseStyle> Styles => _styles;

    public PhraseSectionAnalysis Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate, PhraseStyle style)
    {
        _styles.Add(style);
        return new PhraseSectionAnalysis(new PhraseGrid(0), [], []);
    }
}
