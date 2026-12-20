namespace Sholto.Interface.Bench.LoadStall;

/// <summary>What one load + stem switch on deck 2 cost, measured from before its decode to the end of its settle time.</summary>
/// <param name="Load">1-based load number.</param>
/// <param name="Warmup">True for a warm-up load (it fills the sample-buffer pool).</param>
/// <param name="LoadMs">Wall time from the start of the decode to deck 2 playing from stems.</param>
/// <param name="GcPauseMs">Time the GC paused the whole process (the audio thread included) during the window.</param>
/// <param name="Gen0">Generation-0 collections during the window.</param>
/// <param name="Gen1">Generation-1 collections during the window.</param>
/// <param name="Gen2">Generation-2 (full) collections during the window.</param>
/// <param name="AllocatedMb">Megabytes allocated by every thread during the window.</param>
public sealed record LoadStallSample(int Load, bool Warmup, double LoadMs, double GcPauseMs, int Gen0, int Gen1, int Gen2, double AllocatedMb);
