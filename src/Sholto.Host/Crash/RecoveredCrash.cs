namespace Sholto.Host.Crash;

/// <summary>A crash of an earlier run, pieced together on the next start: when it ended (UTC), the version that ran, the
/// error it printed and the last lines of its log.</summary>
public sealed record RecoveredCrash(DateTime EndedUtc, string Version, string Source, FatalErrorText Error, IReadOnlyList<string> LogLines);
