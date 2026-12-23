namespace Sholto.App.Library.Markers;

/// <summary>Moves every saved position on a track at once, used when the DJ adjusts the track's beatgrid.</summary>
public interface IMarkerGridStore
{
    /// <summary>Rewrite every marker of the track, of every kind (memory cues, saved loops, hot cues, the cue
    /// point), in one save: its position through <paramref name="map"/> and, for saved loops, its end through
    /// <paramref name="mapEnd"/>, which is given the old start and the old end.</summary>
    Task RemapAsync(Guid trackId, Func<double, double> map, Func<double, double, double> mapEnd);
}
