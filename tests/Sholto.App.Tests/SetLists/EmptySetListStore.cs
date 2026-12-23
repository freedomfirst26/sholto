using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

internal sealed class EmptySetListStore : ISetListStore
{
    public Task<IReadOnlyList<SetListSummary>> ListAsync() => Task.FromResult<IReadOnlyList<SetListSummary>>([]);

    public Task<StoredSetList?> FindAsync(Guid id) => Task.FromResult<StoredSetList?>(null);

    public Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);

    public Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);
}
