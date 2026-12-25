using System.Diagnostics;
using Sholto.App.Audio.Timing;

namespace Sholto.App.Audio.Tests.Timing;

public class RuntimeStopWatcherTests
{
    private readonly DateTime _at = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_forced_collection_is_seen_as_a_stop_longer_than_zero()
    {
        var watcher = new RuntimeStopWatcher();
        watcher.Start();
        try
        {
            var waited = Stopwatch.StartNew();
            RuntimeStops stops;
            do
            {
                GC.Collect();
                // The runtime delivers events on its own thread, a little later.
                Thread.Sleep(50);
                stops = watcher.Take();
            }
            while (stops.GcStops == 0 && waited.Elapsed < TimeSpan.FromSeconds(10));

            Assert.True(stops.GcStops > 0);
            Assert.True(stops.LongestMs > 0);
        }
        finally
        {
            watcher.Stop();
        }
    }

    [Fact]
    public void Keeps_the_longest_stop_and_counts_gc_and_other_apart_until_taken()
    {
        var watcher = new RuntimeStopWatcher();

        Stop(watcher, startMs: 0, lengthMs: 3, reason: 1);
        Stop(watcher, startMs: 10, lengthMs: 13, reason: 0);
        Stop(watcher, startMs: 30, lengthMs: 2, reason: 6);

        Assert.Equal(new RuntimeStops(13, 2, 1), watcher.Take());
        Assert.Equal(new RuntimeStops(0, 0, 0), watcher.Take());
    }

    [Fact]
    public void A_restart_with_no_suspension_seen_is_not_counted()
    {
        var watcher = new RuntimeStopWatcher();

        watcher.Observe(RuntimeStopWatcher.RestartEndEventId, _at, 0);

        Assert.Equal(new RuntimeStops(0, 0, 0), watcher.Take());
    }

    [Fact]
    public void Listens_only_between_start_and_stop()
    {
        var watcher = new RuntimeStopWatcher();
        Assert.False(watcher.IsListening);

        watcher.Start();
        Assert.True(watcher.IsListening);

        watcher.Stop();
        Assert.False(watcher.IsListening);
    }

    private void Stop(RuntimeStopWatcher watcher, int startMs, int lengthMs, uint reason)
    {
        watcher.Observe(RuntimeStopWatcher.SuspendBeginEventId, _at.AddMilliseconds(startMs), reason);
        watcher.Observe(RuntimeStopWatcher.RestartEndEventId, _at.AddMilliseconds(startMs + lengthMs), 0);
    }
}
