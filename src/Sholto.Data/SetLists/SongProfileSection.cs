using Sholto.Data.Decks;

namespace Sholto.Data.SetLists;

/// <summary>One section of a song (intro, drop, ...) in whole bars. <paramref name="Energy"/> is 1 to 10, against the
/// song's own loudest section.</summary>
public sealed record SongProfileSection(DeckSectionKind Kind, int StartBar, int Bars, int Energy);
