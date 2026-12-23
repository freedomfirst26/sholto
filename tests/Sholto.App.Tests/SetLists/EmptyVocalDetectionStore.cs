using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Tests.SetLists;

internal sealed class EmptyVocalDetectionStore : IVocalDetectionStore
{
    public Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath) => Task.FromResult<IReadOnlyList<VocalRegion>?>(null);

    public Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions) => Task.CompletedTask;
}
