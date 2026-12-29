using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>A store holding one set.</summary>
internal sealed class OneSetStore(StoredSetList set) : ISetListStore
{
    private readonly StoredSetList _set = set;

    public Task<IReadOnlyList<SetListSummary>> ListAsync() =>
        Task.FromResult<IReadOnlyList<SetListSummary>>([new(_set.Id, _set.Name, _set.Revision, _set.Entries.Count, _set.Joins.Count, _set.UpdatedAt)]);

    public Task<StoredSetList?> FindAsync(Guid id) => Task.FromResult(id == _set.Id ? _set : null);

    public Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);

    public Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);
}
