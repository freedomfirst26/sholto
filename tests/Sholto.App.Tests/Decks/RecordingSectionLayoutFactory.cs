using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;
using Sholto.App.Decks;

namespace Sholto.App.Tests.Decks;

/// <summary>A section layout factory that records the music style of every layout it is asked for and answers an empty layout.</summary>
internal sealed class RecordingSectionLayoutFactory : ISectionLayoutFactory
{
    private readonly SectionLayout _empty = new(new Beatgrid(0, 0, 4, 0), new PhraseGrid(0), []);

    public List<MusicStyle> Styles { get; } = [];

    public SectionLayout Create(BasicAnalysis basic, MusicStyle style)
    {
        Styles.Add(style);
        return _empty;
    }

    public SectionLayout Empty() => _empty;
}
