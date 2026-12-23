namespace Sholto.App.Storage.Entities;

/// <summary>One place in one <see cref="SetList"/>. It has its own id, so the same song can be in a set twice.</summary>
internal sealed class SetListEntry
{
    public Guid Id { get; set; }
    public Guid SetListId { get; set; }
    public Guid TrackId { get; set; }

    /// <summary>0-based order within the set, without gaps.</summary>
    public int Position { get; set; }

    public SetList SetList { get; set; } = null!;
    public Track Track { get; set; } = null!;

    /// <summary>The joins that leave this place. More than one when a sleeping join is kept beside the current one.</summary>
    public ICollection<SetListJoin> JoinsOut { get; set; } = new List<SetListJoin>();
}
