namespace Sholto.App.Audio.Timing;

/// <summary>A copy of the audio callback's timing since the device started.</summary>
/// <param name="Duration">How long each callback took, against <paramref name="DeadlineMs"/>; its misses are the callbacks over the deadline.</param>
/// <param name="Gaps">The time from one callback's start to the next; its misses are the late wake-ups.</param>
/// <param name="DeadlineMs">The buffer period the callbacks have to finish within, in milliseconds.</param>
/// <param name="AudioThreadAllocatedBytes">Bytes the audio thread has allocated since its first callback. -1 when the engine does not count them (the Rust engine's thread is not .NET's).</param>
public sealed record AudioTimingSummary(CallbackTimingSnapshot Duration, CallbackTimingSnapshot Gaps, double DeadlineMs,
    long AudioThreadAllocatedBytes = -1)
{
    /// <summary>Callbacks counted.</summary>
    public long Callbacks => Duration.Count;

    /// <summary>Callbacks that took longer than <see cref="DeadlineMs"/>.</summary>
    public long OverDeadline => Duration.Misses;

    /// <summary>Callbacks that arrived later than the allowed multiple of a buffer after the one before.</summary>
    public long LateCallbacks => Gaps.Misses;

    /// <summary>Longest gap between two successive callbacks.</summary>
    public double MaxGapMs => Gaps.MaxMs;
}
