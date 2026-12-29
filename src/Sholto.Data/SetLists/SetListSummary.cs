namespace Sholto.Data.SetLists;

/// <summary>One saved set list, as the list of sets shows it.</summary>
public sealed record SetListSummary(Guid Id, string Name, int Revision, int Songs, int JoinsPlanned, DateTime UpdatedAt);
