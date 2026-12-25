namespace Sholto.Interface.Bench.Soak;

/// <summary>One report of a soak run, cumulative since its start.</summary>
/// <param name="Elapsed">Time since the run started.</param>
/// <param name="Engine">What the engine counted; <see cref="SoakCounters.DroppedOrders"/> includes refused orders.</param>
/// <param name="TotalPauseMs">Time the .NET garbage collector has paused the process.</param>
/// <param name="LongestPauseMs">The longest single .NET runtime stop, for any reason.</param>
/// <param name="FirstRefusal">The message of the first order that threw, or null.</param>
public sealed record SoakReading(TimeSpan Elapsed, SoakCounters Engine, double TotalPauseMs, double LongestPauseMs, string? FirstRefusal);
