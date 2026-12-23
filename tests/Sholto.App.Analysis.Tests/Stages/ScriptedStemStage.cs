using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Analysis.Tests.Stages;

/// <summary>A stem stage that answers every run with one scripted task and records how it was called.</summary>
internal sealed class ScriptedStemStage(Task<StemAnalysis> result) : IStemStage
{
    private readonly Task<StemAnalysis> _result = result;

    public bool IsAvailable { get; init; }
    public bool CanOverlap { get; init; }
    public List<(string FilePath, int SampleRate, int Channels, CancellationToken Token)> Runs { get; } = [];
    public CancellationToken OverlapToken { get; private set; }

    public Task<bool> CanOverlapBasicAnalysisAsync(CancellationToken ct = default)
    {
        OverlapToken = ct;
        return Task.FromResult(CanOverlap);
    }

    public Task<StemAnalysis> RunAsync(DecodedTrack track, CancellationToken ct = default) =>
        RunAsync(track.FilePath, track.SampleRate, track.Channels, ct);

    public Task<StemAnalysis> RunAsync(string filePath, int sampleRate, int channels, CancellationToken ct = default)
    {
        Runs.Add((filePath, sampleRate, channels, ct));
        return _result;
    }
}
