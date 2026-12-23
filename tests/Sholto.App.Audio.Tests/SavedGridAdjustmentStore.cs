using Sholto.App.Analysis.Stores;

namespace Sholto.App.Audio.Tests;

/// <summary>Every track has the one saved grid adjustment it was built with; writes are counted and dropped.
/// Answers synchronously, so a load applies the adjustment before the call returns.</summary>
internal sealed class SavedGridAdjustmentStore(double? bpmOverride, double offsetSec) : IGridAdjustmentStore
{
    private readonly SavedGridAdjustment? _saved = new(bpmOverride, offsetSec);

    public int Puts { get; private set; }

    public Task<SavedGridAdjustment?> TryGetAsync(string filePath, int gridVersion) =>
        Task.FromResult(_saved);

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        Puts++;
        return Task.CompletedTask;
    }

    /// <summary>The imported grid every track answers with; null (the default) means none was imported.</summary>
    public ImportedGrid? Imported { get; set; }

    public Task<ImportedGrid?> TryGetImportedAsync(string filePath) => Task.FromResult(Imported);
}
