namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>The structural label of a <see cref="SongSection"/>. <c>Build</c> names the build
/// phase, and <see cref="Section"/> is the neutral label for songs without drops.</summary>
public enum SectionKind
{
    Intro,
    Build,
    Drop,
    Breakdown,
    Bridge = 6,   // 4 and 5 were Verse and Chorus; the other kinds keep their numbers
    Outro,
    /// <summary>Neutral section in a song with no drops.</summary>
    Section,
}
