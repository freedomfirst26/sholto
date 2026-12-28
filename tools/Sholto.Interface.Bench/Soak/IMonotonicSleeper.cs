namespace Sholto.Interface.Bench.Soak;

/// <summary>Sleeps until a moment on the monotonic clock.</summary>
public interface IMonotonicSleeper
{
    /// <summary>Returns at or just after <paramref name="ticks"/>, a <see cref="System.Diagnostics.Stopwatch"/> timestamp; at once
    /// when it has passed.</summary>
    void SleepUntil(long ticks);
}
