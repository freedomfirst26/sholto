using Sholto.App.Analysis.Stores;

namespace Sholto.App.Storage.Entities;

/// <summary>One hand edit of a track's green vocal bars: a span of track seconds to erase from (or add to) what the
/// detector found. What it found is kept apart, in <see cref="VocalDetection"/>.</summary>
internal sealed class VocalRegionEdit
{
    public int Id { get; set; }
    public Guid TrackId { get; set; }
    public double StartSec { get; set; }
    public double EndSec { get; set; }
    public VocalRegionEditKind Kind { get; set; }

    public Track Track { get; set; } = null!;
}
