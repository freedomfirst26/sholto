using Sholto.App.Analysis.Stores;

namespace Sholto.App.Audio.Tests;

/// <summary>A store with no saved adjustment (unless one is set) and an imported grid. The imported read waits on
/// <see cref="ImportedRead"/> when it is set, so a test can swap the track mid-read; every write is recorded.</summary>
internal sealed class ImportedGridAdjustmentStore((double Bpm, double DownbeatSec)? imported) : IGridAdjustmentStore
{
    private readonly (double Bpm, double DownbeatSec)? _imported = imported;

    /// <summary>The DJ's own saved adjustment; null (the default) means none was saved.</summary>
    public (double? BpmOverride, double OffsetSec)? Saved { get; set; }

    /// <summary>When set, the imported read completes only when this does.</summary>
    public TaskCompletionSource? ImportedRead { get; set; }

    public List<(string Path, double? BpmOverride, double OffsetSec, int GridVersion)> Puts { get; } = [];

    public Task<(double? BpmOverride, double OffsetSec)?> TryGetAsync(string filePath, int gridVersion) =>
        Task.FromResult(Saved);

    public Task PutAsync(string filePath, double? bpmOverride, double offsetSec, int gridVersion)
    {
        Puts.Add((filePath, bpmOverride, offsetSec, gridVersion));
        return Task.CompletedTask;
    }

    public async Task<(double Bpm, double DownbeatSec)?> TryGetImportedAsync(string filePath)
    {
        if (ImportedRead is { } gate) await gate.Task;
        return _imported;
    }
}
