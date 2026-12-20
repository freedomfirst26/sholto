namespace Sholto.App.Performance;

/// <summary>
/// The recent top-platter jog messages of one deck, with the time each reached the app, for measuring the platter's
/// speed from the messages' own timing. Counting the ticks that happened to land inside each 60 Hz frame (ticks ÷ frame
/// time) aliases the controller's message cadence against the frame cadence: at 4 ms messages a frame catches 4 or 5 of
/// them, so a perfectly steady hand read as a speed swinging ±12 % ten times a second, heard as a warble or a catch in
/// a scrub. Measuring ticks over the span between the first and last message in a short window has no such quantisation.
/// A change of direction starts a fresh window, so reversals are as quick as before. Fixed capacity: no allocation after
/// construction (app thread, ~1 kHz).
/// </summary>
public sealed class PlatterTickWindow
{
    // Messages kept; when full the oldest is dropped (only reached by >Capacity messages inside one window).
    private const int Capacity = 128;

    // Guard: messages spanning less than this were delivered in one burst, and their timing says nothing about speed.
    private const double MinSpanSeconds = 0.002;

    private readonly DateTime[] _times = new DateTime[Capacity];
    private readonly int[] _deltas = new int[Capacity];
    private int _first;
    private int _count;

    /// <summary>Messages currently held.</summary>
    public int Count => _count;

    /// <summary>Forget every message: a new grab, a hand-back, or the platter stopped long enough.</summary>
    public void Clear()
    {
        _first = 0;
        _count = 0;
    }

    /// <summary>One jog message of <paramref name="delta"/> ticks that arrived at <paramref name="at"/>. A message
    /// turning the other way starts a fresh window.</summary>
    public void Add(DateTime at, int delta)
    {
        if (delta == 0) return;
        if (_count > 0 && Math.Sign(_deltas[Index(_count - 1)]) != Math.Sign(delta)) Clear();
        if (_count == Capacity)
        {
            _first = (_first + 1) % Capacity;
            _count--;
        }
        int slot = Index(_count);
        _times[slot] = at;
        _deltas[slot] = delta;
        _count++;
    }

    /// <summary>The platter's signed speed in ticks per second at <paramref name="now"/>, measured over the messages of
    /// the last <paramref name="window"/> (plus the one just before it, so the window's first interval is whole): the
    /// ticks after the first message divided by the time from the first message to the last. Once the next message is
    /// overdue — no message for <paramref name="overdueIntervals"/> of the window's mean intervals, and never less than
    /// <paramref name="overdueMin"/>, so late delivery alone cannot trip it — the hand has stopped: the window is
    /// forgotten and the speed is 0. Null when there is no interval to measure (fewer than two messages, or they
    /// arrived together, within 2 ms); the caller falls back to counting.</summary>
    public double? TicksPerSecond(DateTime now, TimeSpan window, double overdueIntervals, TimeSpan overdueMin)
    {
        if (_count == 0) return null;
        // Keep one message at or before the window's start, so the measured span covers the whole window.
        while (_count > 2 && _times[Index(1)] <= now - window)
        {
            _first = (_first + 1) % Capacity;
            _count--;
        }

        DateTime first = _times[Index(0)];
        DateTime last = _times[Index(_count - 1)];
        double span = (last - first).TotalSeconds;
        double due = _count >= 2 ? overdueIntervals * span / (_count - 1) : 0;
        if ((now - last).TotalSeconds > Math.Max(due, overdueMin.TotalSeconds))
        {
            Clear();
            return 0;
        }
        if (_count < 2 || span < MinSpanSeconds) return null;

        long ticks = 0;
        for (int i = 1; i < _count; i++) ticks += _deltas[Index(i)];
        return ticks / span;
    }

    private int Index(int i) => (_first + i) % Capacity;
}
