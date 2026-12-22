using Sholto.App.Analysis.Stores;

namespace Sholto.App.Tests.Loading;

/// <summary>No grid adjustments are ever stored; the imported grid is whatever <see cref="Imported"/> is set to.</summary>
internal sealed class FakeGridAdjustmentStore : IGridAdjustmentStore
{
    public Task<(double? BpmOverride, double OffsetSec)?> TryGetAsync(string filePath, int gridVersion) =>
        Task.FromResult<(double? BpmOverride, double OffsetSec)?>(null);

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion) => Task.CompletedTask;

    /// <summary>The imported grid every track answers with; null (the default) means none was imported.</summary>
    public (double Bpm, double DownbeatSec)? Imported { get; set; }

    public Task<(double Bpm, double DownbeatSec)?> TryGetImportedAsync(string filePath) => Task.FromResult(Imported);
}
