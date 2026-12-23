namespace Sholto.Data.Timing;

/// <summary>A monotonic tick counter, the one time base the audio callback stamp and the draw-time playhead share. Never goes
/// backwards and is not wall-clock time; only differences mean anything.</summary>
public interface IMonotonicClock
{
    /// <summary>Ticks now.</summary>
    long Ticks { get; }

    /// <summary>Ticks per second.</summary>
    long Frequency { get; }
}
