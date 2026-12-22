namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>What <see cref="IPhraseSectionAnalyzer"/> found in one track: the phrase grid and the sections cut on it,
/// with bars counted from the beat grid's first downbeat.</summary>
/// <param name="Phrases">Where phrase lines fall.</param>
/// <param name="Sections">The labelled sections, in bar order; empty when the track has no usable grid or music.</param>
/// <param name="Changes">Every change point, in bar order, with the phrase line it snapped to (<c>SnappedBar</c> -1 when no
/// cut was made); empty when the track has no usable grid or music.</param>
public sealed record PhraseSectionAnalysis(
    PhraseGrid Phrases, IReadOnlyList<SongSection> Sections, IReadOnlyList<PhraseChangePoint> Changes);
