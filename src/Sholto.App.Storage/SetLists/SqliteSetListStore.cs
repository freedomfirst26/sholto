using Microsoft.EntityFrameworkCore;
using Sholto.App.Library.SetLists;
using Sholto.App.Storage.Database;
using Sholto.Data.SetLists;

namespace Sholto.App.Storage.SetLists;

/// <summary>SQLite-backed store for set lists. It has no tables yet: it holds nothing and saves nothing.</summary>
internal sealed class SqliteSetListStore(IDbContextFactory<SholtoDbContext> factory) : ISetListStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public Task<IReadOnlyList<SetListSummary>> ListAsync() => Task.FromResult<IReadOnlyList<SetListSummary>>([]);

    public Task<StoredSetList?> FindAsync(Guid id) => Task.FromResult<StoredSetList?>(null);

    public Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);

    public Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision) => Task.FromResult(SetListSaveOutcome.NotFound);
}
