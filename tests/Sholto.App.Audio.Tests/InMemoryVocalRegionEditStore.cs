using Sholto.App.Analysis.Stores;

namespace Sholto.App.Audio.Tests;

/// <summary>A vocal-bar edit store that keeps its edits in memory, keyed by path.</summary>
internal sealed class InMemoryVocalRegionEditStore : IVocalRegionEditStore
{
    private readonly Dictionary<string, List<VocalRegionChange>> _edits = [];

    public Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath)
    {
        lock (_edits) return Task.FromResult<IReadOnlyList<VocalRegionChange>>(_edits.TryGetValue(filePath, out var l) ? l.ToList() : []);
    }

    public Task AddAsync(string filePath, VocalRegionChange change)
    {
        lock (_edits)
        {
            if (!_edits.TryGetValue(filePath, out var l)) _edits[filePath] = l = [];
            l.Add(change);
        }
        return Task.CompletedTask;
    }

    public Task ClearAsync(string filePath)
    {
        lock (_edits) _edits.Remove(filePath);
        return Task.CompletedTask;
    }
}
