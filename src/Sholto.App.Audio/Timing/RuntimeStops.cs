namespace Sholto.App.Audio.Timing;

/// <summary>The runtime stops seen in one interval.</summary>
/// <param name="LongestMs">The longest single stop, in milliseconds; 0 when there was none.</param>
/// <param name="GcStops">Stops made for garbage collection. One collection can stop the runtime more than once.</param>
/// <param name="OtherStops">Stops made for anything else, such as the run-time compiler.</param>
public sealed record RuntimeStops(double LongestMs, int GcStops, int OtherStops);
