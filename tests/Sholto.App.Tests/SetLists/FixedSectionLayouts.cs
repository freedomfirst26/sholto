using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Decks;

namespace Sholto.App.Tests.SetLists;

/// <summary>The given sections on whatever grid the analysis has, phrase lines from bar 4.</summary>
internal sealed class FixedSectionLayouts(params SongSection[] sections) : ISectionLayoutFactory
{
    private readonly SongSection[] _sections = sections;

    public SectionLayout Create(BasicAnalysis basic) => new(basic.TrackGrid(), new PhraseGrid(4), _sections);

    public SectionLayout Empty() => new(new Beatgrid(0, 0, 4, 0), new PhraseGrid(0), []);
}
