using Sholto.App.Analysis.Stores;

namespace Sholto.App.Audio.Tests;

/// <summary>Every track has the one saved grid adjustment it was built with; writes are counted and dropped.
/// Answers synchronously, so a load applies the adjustment before the call returns.</summary>
internal sealed class SavedGridAdjustmentStore(double? bpmOverride, double offsetSec) : IGridAdjustmentStore
{
    private readonly (double? BpmOverride, double OffsetSec)? _saved = (bpmOverride, offsetSec);

    public int Puts { get; private set; }

    public Task<(double? BpmOverride, double OffsetSec)?> TryGetAsync(string filePath, int gridVersion) =>
        Task.FromResult(_saved);

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        Puts++;
        return Task.CompletedTask;
    }

    /// <summary>The imported grid every track answers with; null (the default) means none was imported.</summary>
    public (double Bpm, double DownbeatSec)? Imported { get; set; }

    public Task<(double Bpm, double DownbeatSec)?> TryGetImportedAsync(string filePath) => Task.FromResult(Imported);
}
