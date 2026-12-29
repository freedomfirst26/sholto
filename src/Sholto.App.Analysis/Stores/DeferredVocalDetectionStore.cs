using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Stores;

/// <summary>
/// Forwards to the real <see cref="IVocalDetectionStore"/> once the library database has opened; every call awaits
/// <paramref name="store"/> first. A database that failed to open (the task yields null) means no persistence.
/// </summary>
public sealed class DeferredVocalDetectionStore(Task<IVocalDetectionStore?> store) : IVocalDetectionStore
{
    private readonly Task<IVocalDetectionStore?> _store = store;

    public async Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath)
    {
        var s = await _store;
        return s is null ? null : await s.TryGetAsync(filePath);
    }

    public async Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions)
    {
        var s = await _store;
        if (s is not null) await s.PutAsync(filePath, regions);
    }
}
