namespace Sholto.Interface.Bench.Soak;

/// <summary>What an engine has counted since its render loop started.</summary>
/// <param name="Callbacks">Render calls timed.</param>
/// <param name="Late">Calls that started later than the engine's late mark after the one before.</param>
/// <param name="LongestGapMs">The longest time from one call's start to the next.</param>
/// <param name="Faults">Times the sound path threw or faulted.</param>
/// <param name="DroppedOrders">Orders the engine could not apply.</param>
public sealed record SoakCounters(long Callbacks, long Late, double LongestGapMs, long Faults, long DroppedOrders);
