namespace Sholto.Host.Logging;

/// <summary>The daily log files (<c>sholto-&lt;date&gt;.log</c>) in the logs folder.</summary>
public sealed class LogFileOptions
{
    /// <summary>How many days of daily log files are kept, today's included; older ones are deleted at start-up.</summary>
    public int RetentionDays { get; set; } = 14;
}
