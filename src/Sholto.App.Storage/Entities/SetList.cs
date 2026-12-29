namespace Sholto.App.Storage.Entities;

/// <summary>A saved running order: named songs in order (<see cref="SetListEntry"/>), with the joins planned between them
/// (<see cref="SetListJoin"/>).</summary>
internal sealed class SetList
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;

    /// <summary>1 when created, one more with every save. A save names the revision it read, so a late one is refused.</summary>
    public int Revision { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<SetListEntry> Entries { get; set; } = new List<SetListEntry>();
}
