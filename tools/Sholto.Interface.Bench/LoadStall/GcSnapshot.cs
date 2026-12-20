namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The process's garbage-collector counters at one moment.</summary>
/// <param name="TotalPause">Total time the GC has paused the process since it started.</param>
/// <param name="Gen0">Generation-0 collections so far.</param>
/// <param name="Gen1">Generation-1 collections so far.</param>
/// <param name="Gen2">Generation-2 (full) collections so far.</param>
/// <param name="AllocatedBytes">Bytes allocated by every thread so far.</param>
public readonly record struct GcSnapshot(TimeSpan TotalPause, int Gen0, int Gen1, int Gen2, long AllocatedBytes);
