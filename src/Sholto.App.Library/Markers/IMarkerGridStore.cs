namespace Sholto.App.Library.Markers;

/// <summary>Moves every saved position on a track at once, used when the DJ adjusts the track's beatgrid.</summary>
public interface IMarkerGridStore
{
    /// <summary>Rewrite every marker of the track, of every kind (memory cues, saved loops, hot cues, the cue
    /// point), through <paramref name="map"/>: the start and, for saved loops, the end. One save.</summary>
    Task RemapAsync(Guid trackId, Func<double, double> map);
}
