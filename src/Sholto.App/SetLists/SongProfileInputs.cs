using Sholto.App.Analysis.Stores;
using Sholto.Data.Library;
using Sholto.Data.VocalClash;

namespace Sholto.App.SetLists;

/// <summary>Everything small that a song's profile depends on. While these are unchanged a kept profile is still right, and
/// the large stored analysis need not be read again.</summary>
/// <param name="Song">The library row. It is replaced whenever a fact about the song changes, a finished re-analysis
/// included, which the file time cannot show; so it is compared by reference.</param>
/// <param name="Saved">The DJ's own grid correction, or null.</param>
/// <param name="Imported">The grid an import stored, looked up only when there is no correction.</param>
/// <param name="DetectedVocals">Null when the song was never scanned for vocals.</param>
internal sealed record SongProfileInputs(
    TrackSummary Song,
    DateTime FileTimeUtc,
    (double? BpmOverride, double OffsetSec)? Saved,
    (double Bpm, double DownbeatSec)? Imported,
    IReadOnlyList<VocalRegion>? DetectedVocals,
    IReadOnlyList<VocalRegionChange> VocalEdits)
{
    public bool Matches(SongProfileInputs other) =>
        ReferenceEquals(Song, other.Song)
        && FileTimeUtc == other.FileTimeUtc
        && Nullable.Equals(Saved, other.Saved)
        && Nullable.Equals(Imported, other.Imported)
        && (DetectedVocals is null) == (other.DetectedVocals is null)
        && (DetectedVocals ?? []).SequenceEqual(other.DetectedVocals ?? [])
        && VocalEdits.SequenceEqual(other.VocalEdits);
}
