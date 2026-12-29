namespace Sholto.Host.Crash;

/// <summary>How the error output of a run (what the .NET runtime and native libraries print to <c>stderr</c>) is kept,
/// and how much of it goes into a crash log entry on the next start.
/// <c>Main</c> makes the one instance: it is needed before <c>SholtoOptions</c> can be built.</summary>
public sealed class ErrorCaptureOptions
{
    /// <summary>How many of the crashed run's last log lines are copied into its crash log entry.</summary>
    public int LogLines { get; set; } = 100;

    /// <summary>How many lines of error output from just before the fatal error are copied too.</summary>
    public int LinesBefore { get; set; } = 20;

    /// <summary>The most lines of error output copied from the fatal error on. A stack overflow can print thousands.</summary>
    public int LinesAfter { get; set; } = 400;

    /// <summary>How often, in seconds, the terminal's copy of the error output checks whether Sholto is still running.</summary>
    public double MirrorCheckSeconds { get; set; } = 1;
}
