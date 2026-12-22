using Sholto.App.Analysis.Music;

namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>Gives structural labels to already-cut sections from their per-bar features.</summary>
public interface IPhraseSectionLabeler
{
    /// <summary>Returns <paramref name="spans"/> (their Kind is ignored) with kinds assigned.
    /// <paramref name="style"/> is the track's music style; <see cref="MusicStyle.Dance"/> is never
    /// labelled Verse / Chorus.</summary>
    IReadOnlyList<SongSection> Label(BarFeatures features, IReadOnlyList<SongSection> spans, MusicStyle style);
}
