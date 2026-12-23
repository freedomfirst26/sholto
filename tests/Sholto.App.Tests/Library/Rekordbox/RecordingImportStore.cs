using Sholto.App.Library.Import;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>An import store that keeps every batch it is given and reports each item as written. Built gated, it
/// holds the first track batch until <see cref="Release"/>.</summary>
internal sealed class RecordingImportStore(bool gated = false) : ILibraryImportStore
{
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly bool _gated = gated;

    public List<IReadOnlyList<TrackImport>> TrackBatches { get; } = [];
    public List<CrateImport> Crates { get; } = [];
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() => _gate.TrySetResult();

    public async Task<TrackImportOutcome> ApplyTracksAsync(IReadOnlyList<TrackImport> tracks, double samePointToleranceSec)
    {
        TrackBatches.Add(tracks);
        Entered.TrySetResult();
        if (_gated) await _gate.Task;
        return new TrackImportOutcome(
            tracks.Sum(t => t.HotCues.Count),
            tracks.Sum(t => t.Points.Count(p => p.EndSec is null)),
            tracks.Sum(t => t.Points.Count(p => p.EndSec is not null)),
            tracks.Count(t => t.CuePointSec is not null),
            tracks.Count(t => t.GridBpm is not null));
    }

    public Task<CrateImportOutcome> ApplyCratesAsync(IReadOnlyList<CrateImport> crates)
    {
        Crates.AddRange(crates);
        return Task.FromResult(new CrateImportOutcome(crates.Count, 0, crates.Sum(c => c.TrackIds.Count)));
    }
}
