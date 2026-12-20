namespace Sholto.App.Analysis.Stores;

/// <summary>
/// Forwards to the real <see cref="IVocalRegionEditStore"/> once the library database has opened; every call awaits
/// <paramref name="store"/> first. A database that failed to open (the task yields null) means no persistence.
/// </summary>
public sealed class DeferredVocalRegionEditStore(Task<IVocalRegionEditStore?> store) : IVocalRegionEditStore
{
    private readonly Task<IVocalRegionEditStore?> _store = store;

    public async Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath)
    {
        var s = await _store;
        return s is null ? [] : await s.GetAsync(filePath);
    }

    public async Task AddAsync(string filePath, VocalRegionChange change)
    {
        var s = await _store;
        if (s is not null) await s.AddAsync(filePath, change);
    }

    public async Task ClearAsync(string filePath)
    {
        var s = await _store;
        if (s is not null) await s.ClearAsync(filePath);
    }
}
