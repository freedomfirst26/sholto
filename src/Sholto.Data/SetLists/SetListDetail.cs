namespace Sholto.Data.SetLists;

/// <summary>A whole set list: its songs in order, each with the join to the next.</summary>
/// <param name="PlayedSeconds">How long the set lasts as planned.</param>
/// <param name="SeparatedJoins">Saved joins whose two songs are not neighbours now; they return if the songs meet again.</param>
public sealed record SetListDetail(Guid Id, string Name, int Revision, DateTime UpdatedAt,
    IReadOnlyList<SetSong> Songs, double PlayedSeconds, int SeparatedJoins);
