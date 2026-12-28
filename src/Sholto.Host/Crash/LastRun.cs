namespace Sholto.Host.Crash;

/// <summary>What the start found out about the runs before it. <paramref name="Crashed"/>: one of them ended with a fatal
/// error. <paramref name="Notes"/>: a line for the log about each run that did not close normally.</summary>
public sealed record LastRun(bool Crashed, IReadOnlyList<string> Notes, bool StoppedUncleanly = false);
