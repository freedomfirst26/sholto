namespace Sholto.App.Audio.Timing;

/// <summary>Watches for the .NET runtime stopping every managed thread (the audio callback included), for a garbage collection or
/// for anything else, such as the run-time compiler.</summary>
public interface IRuntimeStopWatcher
{
    /// <summary>Starts watching and forgets what was counted before.</summary>
    void Start();

    /// <summary>Stops watching.</summary>
    void Stop();

    /// <summary>The stops seen since <see cref="Start"/> or the previous call, and starts a new interval.</summary>
    RuntimeStops Take();
}
