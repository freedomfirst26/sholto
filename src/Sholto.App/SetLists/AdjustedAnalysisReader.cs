using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="IAdjustedAnalysisReader"/>
/// <remarks>Not written yet: every song reads as not analysed.</remarks>
public sealed class AdjustedAnalysisReader(ISetListStoreHolder stores) : IAdjustedAnalysisReader
{
    private readonly ISetListStoreHolder _stores = stores;

    public Task<BasicAnalysis?> ReadAsync(string filePath) => Task.FromResult<BasicAnalysis?>(null);
}
