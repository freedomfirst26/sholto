using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>The stem worker's place in the app, separating the generated song with the worker's real writer; counts its runs, and
/// can be missing or failing.</summary>
internal sealed class WritingStemStep(StemRoundTripRig rig, LoudSong song) : IStemAnalysisStep
{
    private readonly StemRoundTripRig _rig = rig;
    private readonly LoudSong _song = song;
    private int _runs;

    public string StepName => "stems";
    public bool IsAvailable { get; set; } = true;
    public bool Fails { get; set; }
    public int Runs => _runs;

    public async Task<StemPaths> AnalyzeAsync(string filePath, IAnalysisReporter reporter, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _runs);
        await Task.Yield();
        if (Fails) throw new InvalidOperationException("no model");
        _rig.Write(_song);
        return _rig.Paths;
    }
}
