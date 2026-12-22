namespace Sholto.App.Analysis.Music;

/// <summary>The broad style of music a track is, read once from its genre tag when the track loads. The genre
/// itself stays free text; this is only what the analysis needs to tell apart.</summary>
public enum MusicStyle
{
    /// <summary>No genre tag. Treated as <see cref="Song"/>.</summary>
    Unknown = 0,

    /// <summary>A genre that names no dance style: sections may be Verse / Chorus.</summary>
    Song,

    /// <summary>A dance genre: sections are never Verse / Chorus, and drops follow the dance rules.</summary>
    Dance,
}
