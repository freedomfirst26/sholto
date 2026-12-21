using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data;

namespace Sholto.App.Decks;

/// <inheritdoc cref="ISectionLayoutFactory"/>
public sealed class SectionLayoutFactory(IPhraseSectionAnalyzer analyzer, IPhraseStyleFactory styles, ILog log) : ISectionLayoutFactory
{
    private readonly IPhraseSectionAnalyzer _analyzer = analyzer;
    private readonly IPhraseStyleFactory _styles = styles;
    private readonly ILog _log = log;
    private readonly SectionLayout _empty = new(new Beatgrid(0, 0, 4, 0), new PhraseGrid(0), []);

    public SectionLayout Create(BasicAnalysis basic, string genre)
    {
        var grid = GridOf(basic);
        var style = _styles.Create(genre);
        SectionLayout layout;
        if (grid.IsEmpty)
        {
            layout = new SectionLayout(grid, new PhraseGrid(0), []);
        }
        else
        {
            var analysis = _analyzer.Analyze(basic.Peaks, grid, basic.Peaks.SampleRate, style);
            layout = new SectionLayout(grid, analysis.Phrases, analysis.Sections);
        }
        _log.Info($"song sections: {layout.Sections.Count} " +
            $"(peaks={basic.Peaks.Min.Length}, downbeats={basic.DownbeatTimes.Length}, phase={layout.Phrases.PhaseBar}, style={style})");
        return layout;
    }

    public SectionLayout Empty() => _empty;

    /// <summary>The constant-spacing grid behind the analysis arrays, as long as the peaks (the track).</summary>
    private Beatgrid GridOf(BasicAnalysis basic) =>
        new(basic.BeatTimes, basic.DownbeatTimes, basic.Bpm,
            basic.Peaks.Min.Length * basic.Peaks.SecondsPerPeak);
}
