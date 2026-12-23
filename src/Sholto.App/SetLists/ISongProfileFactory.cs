using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stores;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Data.VocalClash;

namespace Sholto.App.SetLists;

/// <summary>Builds the profile of an analysed song: its grid, sections with their energy, and vocal bars.</summary>
public interface ISongProfileFactory
{
    /// <param name="adjusted">The analysis with the DJ's grid correction applied.</param>
    /// <param name="detected">The vocal bars the stem step found; null when the song was never scanned.</param>
    /// <param name="edits">The DJ's hand edits of those bars.</param>
    SongProfile Create(TrackSummary song, BasicAnalysis adjusted, IReadOnlyList<VocalRegion>? detected, IReadOnlyList<VocalRegionChange> edits);
}
