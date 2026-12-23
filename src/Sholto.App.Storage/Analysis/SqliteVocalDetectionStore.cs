using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis.Stores;
using Sholto.App.Storage.Database;
using Sholto.Data.VocalClash;

namespace Sholto.App.Storage.Analysis;

/// <summary>SQLite-backed store for detected vocal bars. It has no table yet: every song reads as never scanned.</summary>
internal sealed class SqliteVocalDetectionStore(IDbContextFactory<SholtoDbContext> factory) : IVocalDetectionStore
{
    private readonly IDbContextFactory<SholtoDbContext> _factory = factory;

    public Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath) => Task.FromResult<IReadOnlyList<VocalRegion>?>(null);

    public Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions) => Task.CompletedTask;
}
