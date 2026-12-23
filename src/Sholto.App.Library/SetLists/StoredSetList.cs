namespace Sholto.App.Library.SetLists;

/// <summary>A set list as stored. <paramref name="Joins"/> includes the sleeping ones, whose songs are not neighbours now.</summary>
public sealed record StoredSetList(Guid Id, string Name, int Revision, DateTime CreatedAt, DateTime UpdatedAt,
    IReadOnlyList<StoredSetEntry> Entries, IReadOnlyList<StoredSetJoin> Joins);
