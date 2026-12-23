using Sholto.App.Audio.Timing;


namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The load-stall scenario's result: the audio callback's timing over the whole run, and each load's GC cost.</summary>
/// <param name="Timing">The router's callback timing (late callbacks, longest gap) from the simulated sound card.</param>
/// <param name="Loads">One entry per load + stem switch, warm-up loads first.</param>
/// <param name="AudioThreadAllocatedBytes">Bytes the audio thread allocated from the first load to the end: the loads and stem
/// switches must not make the callback path allocate.</param>
public sealed record LoadStallReport(AudioTimingSummary Timing, IReadOnlyList<LoadStallSample> Loads, long AudioThreadAllocatedBytes)
{
    /// <summary>The measured loads (not the warm-up ones).</summary>
    public IEnumerable<LoadStallSample> Measured => Loads.Where(l => !l.Warmup);

    /// <summary>The whole report as plain text lines, one per load plus a timing line.</summary>
    public IEnumerable<string> Lines()
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        yield return string.Format(inv,
            "callbacks={0} late={1} over-deadline={2} max-gap={3:F1}ms gap-p99={4:F2}ms deadline={5:F1}ms audio-thread-alloc-during-loads={6}B",
            Timing.Callbacks, Timing.LateCallbacks, Timing.OverDeadline, Timing.MaxGapMs, Timing.Gaps.P99Ms, Timing.DeadlineMs,
            AudioThreadAllocatedBytes);
        foreach (var l in Loads)
            yield return string.Format(inv, "load {0}{7}: {1:F0} ms, gc-pause={2:F1} ms, gen0={3} gen1={4} gen2={5}, allocated={6:F0} MB",
                l.Load, l.LoadMs, l.GcPauseMs, l.Gen0, l.Gen1, l.Gen2, l.AllocatedMb, l.Warmup ? " (warm-up)" : "");
    }
}
