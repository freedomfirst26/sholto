using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>A phrase analyzer that always answers phrase lines every 8 bars from a set phase bar, so a test
/// decides where the lines fall instead of the heuristic.</summary>
internal sealed class FixedPhaseSectionAnalyzer(int phaseBar) : IPhraseSectionAnalyzer
{
    private readonly int _phaseBar = phaseBar;

    public (PhraseGrid Phrases, IReadOnlyList<SongSection> Sections) Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate, string genre)
        => (new PhraseGrid(_phaseBar), []);
}
