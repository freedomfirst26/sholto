using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.Data.Logging;

namespace Sholto.App.Analysis.Stages;

/// <summary>Runs the inner stem stage. It will save the vocal bars that stage finds; for now it only forwards.</summary>
public sealed class VocalSavingStemStage(IStemStage inner, IVocalDetectionStore store, ILog log) : IStemStage
{
    private readonly IStemStage _inner = inner;
    private readonly IVocalDetectionStore _store = store;
    private readonly ILog _log = log;

    public bool IsAvailable => _inner.IsAvailable;

    public Task<bool> CanOverlapBasicAnalysisAsync(CancellationToken ct = default) => _inner.CanOverlapBasicAnalysisAsync(ct);

    public Task<StemAnalysis> RunAsync(DecodedTrack track, CancellationToken ct = default) => _inner.RunAsync(track, ct);

    public Task<StemAnalysis> RunAsync(string filePath, int sampleRate, int channels, CancellationToken ct = default) =>
        _inner.RunAsync(filePath, sampleRate, channels, ct);
}
