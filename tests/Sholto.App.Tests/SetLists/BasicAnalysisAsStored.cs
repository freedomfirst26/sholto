using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.Tests.SetLists;

/// <summary>Every track already has this analysis.</summary>
internal sealed class BasicAnalysisAsStored(BasicAnalysis stored) : IAnalysisProvider
{
    private readonly BasicAnalysis _stored = stored;

    public Task<BasicAnalysis> GetAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_stored);

    public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default) =>
        new BasicAnalysisRequest(_ => Task.FromResult(_stored));

    public Task<BasicAnalysis> RecomputeAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_stored);
}
