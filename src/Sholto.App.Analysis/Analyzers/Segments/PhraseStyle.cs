namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>The labelling style a track's genre tag picks for its sections. Only the phrase labeler uses it; the
/// track's genre itself stays free text.</summary>
public enum PhraseStyle
{
    /// <summary>No genre tag. Labelled as <see cref="Song"/>.</summary>
    Unknown = 0,
    /// <summary>A genre that names no dance style: Verse / Chorus allowed, song drop level.</summary>
    Song,
    /// <summary>A dance genre: never Verse / Chorus, the dance drop level and release rule.</summary>
    Dance,
}
