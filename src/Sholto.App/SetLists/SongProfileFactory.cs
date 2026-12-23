using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Stores;
using Sholto.App.Decks;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.VocalClash;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongProfileFactory"/>
/// <remarks>Not written yet: every profile says the song needs analysis.</remarks>
public sealed class SongProfileFactory(ISectionLayoutFactory layouts, IBarFeatureExtractor bars, IVocalRegionsFactory vocals)
    : ISongProfileFactory
{
    private readonly ISectionLayoutFactory _layouts = layouts;
    private readonly IBarFeatureExtractor _bars = bars;
    private readonly IVocalRegionsFactory _vocals = vocals;

    public SongProfile Create(TrackSummary song, BasicAnalysis adjusted, IReadOnlyList<VocalRegion>? detected, IReadOnlyList<VocalRegionChange> edits) =>
        new(song.TrackId, SongProfileState.NeedsAnalysis);
}
