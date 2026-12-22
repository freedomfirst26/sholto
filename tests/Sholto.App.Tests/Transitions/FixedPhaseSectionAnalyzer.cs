using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Transitions;

/// <summary>A phrase analyzer that always answers phrase lines every 8 bars from a set phase bar, so a test
/// decides where the lines fall instead of the heuristic.</summary>
internal sealed class FixedPhaseSectionAnalyzer(int phaseBar) : IPhraseSectionAnalyzer
{
    private readonly int _phaseBar = phaseBar;

    public PhraseSectionAnalysis Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate, MusicStyle style)
        => new(new PhraseGrid(_phaseBar), [], []);
}
