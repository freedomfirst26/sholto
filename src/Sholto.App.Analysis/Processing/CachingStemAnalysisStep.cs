using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Logging;

namespace Sholto.App.Analysis.Processing;

/// <summary>
/// Decorator: caching is not <see cref="IStemAnalysisStep"/>'s concern, so it lives
/// here instead of inside <see cref="ToolStemAnalysisStep"/> (which now runs stem worker
/// unconditionally, every time it's asked). Hit → return the cached
/// <see cref="StemPaths"/> without ever touching the inner step; miss → delegate to
/// it (a real stem worker run, 30-180 s).
///
/// A set from before stems had a manifest is a miss: the track is separated again, and the worker replaces the old files
/// once the new ones are complete. Only when that cannot be done (no worker, or the run failed, for instance offline before the
/// model was downloaded) are the old stems handed out, and <see cref="IStemDecoder"/> marks them as not matching the track.
///
/// The inner step and the cache agree on where a track's stems live because the
/// composition root hands both the same <c>workspaceFor</c> function — see
/// <see cref="StemFilePresence"/>'s own comment.
/// </summary>
public sealed class CachingStemAnalysisStep(IStemAnalysisStep inner, IStemPresence cache, ILog log) : IStemAnalysisStep
{
    private readonly IStemAnalysisStep _inner = inner;
    private readonly IStemPresence _cache = cache;
    private readonly ILog _log = log;

    public string StepName => _inner.StepName;
    public bool IsAvailable => _inner.IsAvailable;

    public bool CanSupply(string filePath) =>
        _inner.IsAvailable || _cache.TryGet(filePath) is not null || _cache.TryGetOld(filePath) is not null;

    public async Task<StemPaths> AnalyzeAsync(
        string filePath, IAnalysisReporter reporter, CancellationToken ct = default)
    {
        var cached = _cache.TryGet(filePath);
        if (cached is not null)
        {
            reporter.Complete(filePath, StepName, "cached");
            return cached;
        }

        if (!_inner.IsAvailable && _cache.TryGetOld(filePath) is { } kept)
        {
            _log.Warn("using stems from an older version as they are: the stem worker is not available to separate the track again");
            reporter.Complete(filePath, StepName, "cached");
            return kept;
        }

        try
        {
            return await _inner.AnalyzeAsync(filePath, reporter, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && _cache.TryGetOld(filePath) is not null)
        {
            _log.Warn($"using stems from an older version as they are: separating the track again failed: {ex.Message}");
            reporter.Complete(filePath, StepName, "cached");
            return _cache.TryGetOld(filePath)!;
        }
    }
}
