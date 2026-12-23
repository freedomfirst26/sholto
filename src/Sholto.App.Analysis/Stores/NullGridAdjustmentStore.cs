namespace Sholto.App.Analysis.Stores;

/// <summary>The do-nothing store — always a miss, writes go nowhere.</summary>
public sealed class NullGridAdjustmentStore : IGridAdjustmentStore
{
    public Task<SavedGridAdjustment?> TryGetAsync(string filePath, int gridVersion) =>
        Task.FromResult<SavedGridAdjustment?>(null);
    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion) => Task.CompletedTask;
    public Task<ImportedGrid?> TryGetImportedAsync(string filePath) =>
        Task.FromResult<ImportedGrid?>(null);
}
