using System.Collections.Concurrent;
using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Tests.Stages;

/// <summary>A vocal store that records every save, then runs <paramref name="onPut"/> to finish, hang or throw.</summary>
internal sealed class ScriptedVocalDetectionStore(Func<Task> onPut) : IVocalDetectionStore
{
    private readonly Func<Task> _onPut = onPut;
    private readonly ConcurrentQueue<(string FilePath, IReadOnlyList<VocalRegion> Regions)> _puts = new();

    public IReadOnlyList<(string FilePath, IReadOnlyList<VocalRegion> Regions)> Puts => _puts.ToArray();

    public Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath) => Task.FromResult<IReadOnlyList<VocalRegion>?>(null);

    public Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions)
    {
        _puts.Enqueue((filePath, regions));
        return _onPut();
    }
}
