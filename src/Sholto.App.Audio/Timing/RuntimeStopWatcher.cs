using System.Diagnostics.Tracing;

namespace Sholto.App.Audio.Timing;

/// <summary>Times each runtime stop from the runtime's own events: from the start of the suspension to the end of the restart.
/// Nothing is listened to until <see cref="Start"/>. The runtime hands events to an <see cref="EventListener"/> on its own
/// dispatcher thread, never on the thread that raised them, so none of this runs on the audio thread. They arrive a little after
/// the fact, so a stop just before <see cref="Take"/> may be counted in the next interval.</summary>
public sealed class RuntimeStopWatcher : IRuntimeStopWatcher
{
    // Event ids of the Microsoft-Windows-DotNETRuntime source.
    internal const int RestartEndEventId = 3;
    internal const int SuspendBeginEventId = 9;

    // The runtime's reasons for a suspension that are garbage collection (SUSPEND_FOR_GC and SUSPEND_FOR_GC_PREP).
    private const uint ReasonGc = 1;
    private const uint ReasonGcPrep = 6;

    // Guards the counts: the dispatcher thread writes them and the report timer's thread takes them.
    private readonly object _gate = new();
    private Listener? _listener;
    private DateTime? _suspendedAt;
    private bool _suspendedForGc;
    private double _longestMs;
    private int _gcStops;
    private int _otherStops;

    internal bool IsListening => _listener is not null;

    public void Start()
    {
        lock (_gate)
        {
            _suspendedAt = null;
            Reset();
        }
        // Outside the lock: enabling and disabling events can wait for the dispatcher thread, which takes the lock.
        _listener ??= new Listener(this);
    }

    public void Stop()
    {
        _listener?.Dispose();
        _listener = null;
    }

    public RuntimeStops Take()
    {
        lock (_gate)
        {
            var stops = new RuntimeStops(_longestMs, _gcStops, _otherStops);
            Reset();
            return stops;
        }
    }

    /// <summary>One suspend-begin or restart-end event; <paramref name="reason"/> is read from suspend-begin only.</summary>
    internal void Observe(int eventId, DateTime at, uint reason)
    {
        lock (_gate)
        {
            if (eventId == SuspendBeginEventId)
            {
                _suspendedAt = at;
                _suspendedForGc = reason is ReasonGc or ReasonGcPrep;
            }
            else if (eventId == RestartEndEventId && _suspendedAt is { } begin)
            {
                _suspendedAt = null;
                _longestMs = Math.Max(_longestMs, (at - begin).TotalMilliseconds);
                if (_suspendedForGc) _gcStops++;
                else _otherStops++;
            }
        }
    }

    private void Reset()
    {
        _longestMs = 0;
        _gcStops = 0;
        _otherStops = 0;
    }

    private sealed class Listener(RuntimeStopWatcher watcher) : EventListener
    {
        private const string RuntimeSourceName = "Microsoft-Windows-DotNETRuntime";
        private const EventKeywords GcKeyword = (EventKeywords)0x1;

        // Set before the base constructor runs, which is when events can first arrive.
        private readonly RuntimeStopWatcher _watcher = watcher;

        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            if (eventSource.Name == RuntimeSourceName) EnableEvents(eventSource, EventLevel.Informational, GcKeyword);
        }

        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            var id = eventData.EventId;
            if (id != SuspendBeginEventId && id != RestartEndEventId) return;
            if (eventData.EventSource.Name != RuntimeSourceName) return;
            // Suspend-begin's first field is the reason.
            var reason = id == SuspendBeginEventId && eventData.Payload is [uint first, ..] ? first : 0u;
            _watcher.Observe(id, eventData.TimeStamp, reason);
        }
    }
}
