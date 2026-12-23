using Sholto.App.Analysis.Stores;

namespace Sholto.App.Tests.SetLists;

/// <summary>Every song has the one saved correction and the one imported grid set here (null = none). Answers at once and
/// counts the writes.</summary>
internal sealed class StoredGrids : IGridAdjustmentStore
{
    public (double? BpmOverride, double OffsetSec)? Saved { get; set; }

    public (double Bpm, double DownbeatSec)? Imported { get; set; }

    public int Writes { get; private set; }

    public Task<(double? BpmOverride, double OffsetSec)?> TryGetAsync(string filePath, int gridVersion) => Task.FromResult(Saved);

    public Task<(double Bpm, double DownbeatSec)?> TryGetImportedAsync(string filePath) => Task.FromResult(Imported);

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        Writes++;
        return Task.CompletedTask;
    }
}
