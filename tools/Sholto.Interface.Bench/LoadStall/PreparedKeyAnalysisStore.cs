using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Stores;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>A key cache in which every track has already been analysed, as in a set prepared beforehand: the load-stall
/// scenario measures loading, not a first-ever key analysis (which a load superseded within a second never finishes, so it
/// would never be cached and would rerun on every load).</summary>
public sealed class PreparedKeyAnalysisStore : IKeyAnalysisStore
{
    private readonly KeyAnalysis _prepared = new(Key: null);

    /// <inheritdoc/>
    public Task<KeyAnalysis?> TryGetAsync(string filePath) => Task.FromResult<KeyAnalysis?>(_prepared);

    /// <inheritdoc/>
    public Task PutAsync(string filePath, KeyAnalysis key) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task<IReadOnlyDictionary<string, KeyAnalysis>> GetAllAsync() =>
        Task.FromResult<IReadOnlyDictionary<string, KeyAnalysis>>(new Dictionary<string, KeyAnalysis>());
}
