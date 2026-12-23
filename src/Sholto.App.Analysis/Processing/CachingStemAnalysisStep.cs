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
/// A set from before stem files had a manifest is a miss: its levels and timing cannot be trusted, so loading the track
/// separates it again, and the worker replaces the old files only when the new ones are complete. Only when that is
/// impossible (no separator, or the run failed) is the old set returned; its decode is marked
/// (<see cref="StemSamples.AtTrueLevel"/>), so it is never subtracted from the track.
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

    public bool CanAnalyze(string filePath)
    {
        if (_inner.IsAvailable) return true;
        try { return _cache.TryGet(filePath) is not null || _cache.TryGetOld(filePath) is not null; }
        catch (InvalidOperationException) { return false; } // no analysis folder in use yet
    }

    public async Task<StemPaths> AnalyzeAsync(
        string filePath, IAnalysisReporter reporter, CancellationToken ct = default)
    {
        var cached = _cache.TryGet(filePath);
        if (cached is not null)
        {
            reporter.Complete(filePath, StepName, "cached");
            return cached;
        }

        var old = _cache.TryGetOld(filePath);
        if (old is null) return await _inner.AnalyzeAsync(filePath, reporter, ct);
        if (!_inner.IsAvailable) return UseOld(old, "the separator is not installed");

        _log.Info($"separating again, the stems were made by an older version: {filePath}");
        try
        {
            return await _inner.AnalyzeAsync(filePath, reporter, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            return UseOld(old, ex.Message);
        }

        StemPaths UseOld(StemPaths paths, string reason)
        {
            _log.Warn($"playing the older stems of {filePath}, whose levels may be off: {reason}");
            reporter.Complete(filePath, StepName, "older stems");
            return paths;
        }
    }
}
