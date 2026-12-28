using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Timing;
using Sholto.App.Memory;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakRunner"/>
public sealed class SoakRunner(ISoakPresser presser, ISoakAllocator allocator, IGcMeter gc, IRuntimeStopWatcher stops,
    IGcLatencyPolicy gcLatency, IOptions<SoakOptions> options) : ISoakRunner
{
    // The runtime's events arrive a little after the stop they tell of.
    private readonly TimeSpan _eventsLag = TimeSpan.FromMilliseconds(200);
    private readonly ISoakPresser _presser = presser;
    private readonly ISoakAllocator _allocator = allocator;
    private readonly IGcMeter _gc = gc;
    private readonly IRuntimeStopWatcher _stops = stops;
    private readonly IGcLatencyPolicy _gcLatency = gcLatency;
    private readonly SoakOptions _options = options.Value;

    public SoakReading Run(Func<SoakShape, ISoakEngine> create, SoakShape shape, SoakLoad load, bool allocating,
        TimeSpan duration, Action<SoakReading> report)
    {
        using var engine = create(shape);
        try
        {
            _presser.Start(engine, shape.Decks);
            _allocator.Prepare(load);
            // Start from a settled heap, so that what follows is the run's own cost.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            // As the app does while a deck plays.
            _gcLatency.EnterPlaying();
            _stops.Start();
            Thread.Sleep(_eventsLag);
            _stops.Take();
            var before = _gc.Take();
            double longestPause = 0;

            SoakReading Reading(TimeSpan elapsed)
            {
                longestPause = Math.Max(longestPause, _stops.Take().LongestMs);
                var counted = engine.Read();
                return new SoakReading(elapsed, counted with { DroppedOrders = counted.DroppedOrders + _presser.Refused },
                    (_gc.Take().TotalPause - before.TotalPause).TotalMilliseconds, longestPause, _presser.FirstRefusal);
            }

            engine.Start();
            if (allocating) _allocator.Start(load);
            var clock = Stopwatch.StartNew();
            var nextReport = _options.ReportInterval;
            while (clock.Elapsed < duration)
            {
                _presser.Tick(clock.Elapsed);
                engine.Tick();
                if (clock.Elapsed >= nextReport)
                {
                    report(Reading(clock.Elapsed));
                    nextReport += _options.ReportInterval;
                }
                Thread.Sleep(_options.ControlTick);
            }

            // Read with the loop still running: stopping it is not part of the soak.
            var last = Reading(clock.Elapsed);
            _allocator.Stop();
            engine.Stop();
            Thread.Sleep(_eventsLag);
            return last with { LongestPauseMs = Math.Max(last.LongestPauseMs, _stops.Take().LongestMs) };
        }
        finally
        {
            _allocator.Stop();
            engine.Stop();
            _presser.Finish();
            _stops.Stop();
            _gcLatency.LeavePlaying();
        }
    }
}
