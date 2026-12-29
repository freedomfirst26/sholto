using Sholto.App.Analysis.Stores;

namespace Sholto.App.Audio.Tests;

/// <summary>A grid store whose answer about a saved adjustment waits for the test; writes are recorded.</summary>
internal sealed class GatedGridAdjustmentStore : IGridAdjustmentStore
{
    private readonly TaskCompletionSource<SavedGridAdjustment?> _answer = new();

    public List<(string Path, double? BpmOverride, double OffsetSec)> Puts { get; } = [];

    /// <summary>Answers the read under way, on the calling thread.</summary>
    public void Answer(SavedGridAdjustment? saved) => _answer.SetResult(saved);

    public Task<SavedGridAdjustment?> TryGetAsync(string filePath, int gridVersion) => _answer.Task;

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        Puts.Add((filePath, bpmOverride, offsetSec));
        return Task.CompletedTask;
    }

    public Task<ImportedGrid?> TryGetImportedAsync(string filePath) => Task.FromResult<ImportedGrid?>(null);
}
