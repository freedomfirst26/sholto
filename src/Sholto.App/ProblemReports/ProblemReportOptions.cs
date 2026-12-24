namespace Sholto.App.ProblemReports;

/// <summary>How much goes into a problem report.</summary>
public sealed class ProblemReportOptions
{
    /// <summary>How many of the newest daily logs.</summary>
    public int DailyLogs { get; set; } = 7;

    /// <summary>How many of the newest crash logs.</summary>
    public int CrashLogs { get; set; } = 10;

    /// <summary>How many of the newest error output files (the running Sholto's among them).</summary>
    public int ErrorOutputs { get; set; } = 5;

    /// <summary>The most of one log that is copied, in megabytes; a longer one loses its beginning. Keeps the zip small
    /// enough to attach to an issue.</summary>
    public int MaxLogMegabytes { get; set; } = 10;
}
