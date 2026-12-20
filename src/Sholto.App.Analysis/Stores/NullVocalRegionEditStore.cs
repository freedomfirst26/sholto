namespace Sholto.App.Analysis.Stores;

/// <summary>The do-nothing store — always empty, writes go nowhere.</summary>
public sealed class NullVocalRegionEditStore : IVocalRegionEditStore
{
    public Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath) =>
        Task.FromResult<IReadOnlyList<VocalRegionChange>>([]);

    public Task AddAsync(string filePath, VocalRegionChange change) => Task.CompletedTask;

    public Task ClearAsync(string filePath) => Task.CompletedTask;
}
