namespace Sholto.App.Analysis.Analyzers.Segments;

/// <summary>Which genre tags pick which <see cref="PhraseStyle"/>.</summary>
public sealed record PhraseStyleOptions
{
    /// <summary>Genre tags that mean dance music: a track whose genre contains one of these (case and punctuation
    /// ignored, so "Drum & Bass", "drum and bass" and "DnB" all match) is never labelled Verse or Chorus, only
    /// Intro / Build / Drop / Breakdown / Outro or the neutral Section. An empty or other genre keeps the song labels.</summary>
    public IReadOnlyList<string> DanceGenres { get; init; } =
    [
        "drum", "dnb", "jungle", "neurofunk", "liquid", "house", "techno", "trance", "dubstep", "garage",
        "breakbeat", "breaks", "bassline", "hardstyle", "hardcore", "edm", "dance", "electro",
    ];
}
