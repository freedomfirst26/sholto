using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Transitions;

/// <summary>A phrase analyzer that always answers phrase lines every 8 bars from a set phase bar, and the sections it was
/// given (none unless told), so a test decides where the lines and the sections fall instead of the heuristic.</summary>
internal sealed class FixedPhaseSectionAnalyzer(int phaseBar, params IReadOnlyList<SongSection> sections) : IPhraseSectionAnalyzer
{
    private readonly int _phaseBar = phaseBar;
    private readonly IReadOnlyList<SongSection> _sections = sections;

    public PhraseSectionAnalysis Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate)
        => new(new PhraseGrid(_phaseBar), _sections, []);
}
