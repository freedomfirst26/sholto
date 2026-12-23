using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Tests.SetLists;

/// <summary>Every song has the detected vocals and hand edits set here (no detection = never scanned). Counts the writes.</summary>
internal sealed class StoredVocals : IVocalDetectionStore, IVocalRegionEditStore
{
    public IReadOnlyList<VocalRegion>? Detected { get; set; }

    public IReadOnlyList<VocalRegionChange> Edits { get; set; } = [];

    public int Writes { get; private set; }

    public Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath) => Task.FromResult(Detected);

    public Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath) => Task.FromResult(Edits);

    public Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions) => Write();

    public Task AddAsync(string filePath, VocalRegionChange change) => Write();

    public Task ClearAsync(string filePath) => Write();

    private Task Write()
    {
        Writes++;
        return Task.CompletedTask;
    }
}
