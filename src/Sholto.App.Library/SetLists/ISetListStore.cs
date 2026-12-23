using Sholto.Data.SetLists;

namespace Sholto.App.Library.SetLists;

/// <summary>Persistence port for set lists.</summary>
public interface ISetListStore
{
    /// <summary>Every set, newest edit first.</summary>
    Task<IReadOnlyList<SetListSummary>> ListAsync();

    Task<StoredSetList?> FindAsync(Guid id);

    /// <summary>Writes the whole set in one transaction. <paramref name="expectedRevision"/> 0 inserts it. The store sets
    /// the revision to <paramref name="expectedRevision"/> + 1.</summary>
    Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision);

    Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision);
}
