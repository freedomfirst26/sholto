using System.Runtime.InteropServices;

namespace Sholto.Interface.Bench.Soak;

/// <summary><c>clock_nanosleep</c> to an absolute time: <see cref="Thread.Sleep(int)"/> only counts whole milliseconds, too coarse
/// for a 2.7 ms block, and spinning would take a core from the thing measured. Linux, where Stopwatch timestamps are
/// CLOCK_MONOTONIC in nanoseconds.</summary>
public sealed class MonotonicSleeper : IMonotonicSleeper
{
    private const int ClockMonotonic = 1;
    private const int TimerAbsoluteTime = 1;
    private const int Interrupted = 4;
    private const long NanosecondsPerSecond = 1_000_000_000;

    public void SleepUntil(long ticks)
    {
        var until = new Timespec { Seconds = ticks / NanosecondsPerSecond, Nanoseconds = ticks % NanosecondsPerSecond };
        int error;
        do error = ClockNanosleep(ClockMonotonic, TimerAbsoluteTime, in until, IntPtr.Zero);
        while (error == Interrupted);
        if (error != 0) throw new InvalidOperationException($"clock_nanosleep failed with error {error}");
    }

    [DllImport("libc.so.6", EntryPoint = "clock_nanosleep")]
    private static extern int ClockNanosleep(int clockId, int flags, in Timespec request, IntPtr remaining);
}
