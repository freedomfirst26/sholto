using System.Diagnostics;

using Sholto.Data.Timing;

namespace Sholto.Interface.MainUI.Controls.Playhead;

/// <summary>The <see cref="IMonotonicClock"/> over <see cref="Stopwatch"/>; the same ticks the audio callback timing uses.</summary>
public sealed class StopwatchMonotonicClock : IMonotonicClock
{
    public long Ticks => Stopwatch.GetTimestamp();

    public long Frequency => Stopwatch.Frequency;
}
