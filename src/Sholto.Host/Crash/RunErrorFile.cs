namespace Sholto.Host.Crash;

/// <summary>What the name of a run's error output file says: which process it was, when it started (UTC), and whether
/// it closed normally.</summary>
public readonly record struct RunErrorFile(DateTime StartedUtc, int ProcessId, bool ClosedNormally);
