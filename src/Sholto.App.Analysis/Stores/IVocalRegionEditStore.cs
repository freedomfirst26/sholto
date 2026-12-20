namespace Sholto.App.Analysis.Stores;

/// <summary>
/// Persistence port for one track's hand edits of its vocal bars ("Not vocals"). Keyed by track path, like
/// <see cref="IGridAdjustmentStore"/>. The detected bars are never stored; these edits are applied on top of them
/// every time the track loads.
/// </summary>
public interface IVocalRegionEditStore
{
    /// <summary>The track's edits in the order they were made; empty when none, or the track is not in the library.</summary>
    Task<IReadOnlyList<VocalRegionChange>> GetAsync(string filePath);

    /// <summary>Saves one more edit for the track.</summary>
    Task AddAsync(string filePath, VocalRegionChange change);

    /// <summary>Forgets every edit of the track, so the detected bars show as they were found.</summary>
    Task ClearAsync(string filePath);
}
