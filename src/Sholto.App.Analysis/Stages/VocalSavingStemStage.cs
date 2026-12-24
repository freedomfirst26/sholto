using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.Data.Logging;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Stages;

/// <summary>Runs the inner stem stage and saves the vocal regions it finds, so they are known without loading the song
/// again. The save runs in the background: the caller never waits for it, and a failed save is only logged.</summary>
public sealed class VocalSavingStemStage(IStemStage inner, IVocalDetectionStore store, ILog log) : IStemStage
{
    private readonly IStemStage _inner = inner;
    private readonly IVocalDetectionStore _store = store;
    private readonly ILog _log = log;

    public bool IsAvailable => _inner.IsAvailable;

    public Task<bool> CanOverlapBasicAnalysisAsync(CancellationToken ct = default) => _inner.CanOverlapBasicAnalysisAsync(ct);

    public async Task<StemAnalysis> RunAsync(DecodedTrack track, CancellationToken ct = default) =>
        StartSave(track.FilePath, await _inner.RunAsync(track, ct));

    public async Task<StemAnalysis> RunAsync(string filePath, int sampleRate, int channels, CancellationToken ct = default) =>
        StartSave(filePath, await _inner.RunAsync(filePath, sampleRate, channels, ct));

    // The deck is waiting for the stems, so the save runs on the pool: SQLite does its work on the calling thread.
    // Only the regions are handed over, not the analysis with its large sample buffers.
    private StemAnalysis StartSave(string filePath, StemAnalysis analysis)
    {
        var regions = analysis.Vocals;
        _ = Task.Run(() => SaveAsync(filePath, regions));
        return analysis;
    }

    private async Task SaveAsync(string filePath, IReadOnlyList<VocalRegion> regions)
    {
        try
        {
            await _store.PutAsync(filePath, regions);
        }
        catch (Exception ex)
        {
            _log.Error($"saving the vocals of {Path.GetFileName(filePath)} failed: {ex.Message}");
        }
    }
}
