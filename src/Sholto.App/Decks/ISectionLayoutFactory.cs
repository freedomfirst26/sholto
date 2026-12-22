using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Music;

namespace Sholto.App.Decks;

/// <summary>Builds the <see cref="SectionLayout"/> of a track from its basic analysis.</summary>
public interface ISectionLayoutFactory
{
    /// <summary>Recomputes the phrase grid and sections from the peaks and the grid in
    /// <paramref name="basic"/>. An empty grid gives no sections. <paramref name="style"/> is the
    /// track's music style; dance tracks get dance section labels only.</summary>
    SectionLayout Create(BasicAnalysis basic, MusicStyle style);

    /// <summary>The layout of a deck with no track: an empty grid, a default phrase grid, no sections.</summary>
    SectionLayout Empty();
}
