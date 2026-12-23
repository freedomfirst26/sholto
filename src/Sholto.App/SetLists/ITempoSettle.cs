namespace Sholto.App.SetLists;

/// <summary>After a join, eases a deck from the outgoing song's tempo back to its own.</summary>
public interface ITempoSettle
{
    void Begin(int deck);

    /// <summary>One frame of the way; nothing when no deck is settling.</summary>
    void OnFrame();

    /// <summary>Stop where the tempo is now.</summary>
    void Cancel();
}
