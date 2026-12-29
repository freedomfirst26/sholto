using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Stores;

/// <summary>Persistence port for the vocal bars the stem step found, keyed by track path. The DJ's hand edits are kept apart,
/// in <see cref="IVocalRegionEditStore"/>.</summary>
public interface IVocalDetectionStore
{
    /// <summary>The detected bars, empty when there are none. Null: never scanned, or the file changed since.</summary>
    Task<IReadOnlyList<VocalRegion>?> TryGetAsync(string filePath);

    Task PutAsync(string filePath, IReadOnlyList<VocalRegion> regions);
}
