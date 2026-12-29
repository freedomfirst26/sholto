using System.Globalization;
using System.Text;

namespace Sholto.Host.Crash;

/// <summary>Appends crash entries to <c>crash-&lt;yyyy-MM-dd&gt;.log</c> (UTC date) in the crash log folder,
/// creating the folder if it is missing. An entry holds the UTC time, the app version, the source, and
/// <see cref="Exception.ToString"/>: type, message and full stack, inner exceptions included. An entry for an
/// earlier run holds the error that run printed and its last log lines instead.</summary>
public sealed class CrashLogWriter(ICrashLogLocator locator, ICrashAppVersion version, TimeProvider time) : ICrashLogWriter
{
    private readonly ICrashLogLocator _locator = locator;
    private readonly ICrashAppVersion _version = version;
    private readonly TimeProvider _time = time;

    public string Write(string source, Exception exception)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        var entry = Header(now, _version.Version, source)
            .AppendLine($"Exception: {exception.GetType().FullName}: {exception.Message}")
            .AppendLine(exception.ToString())
            .AppendLine();
        return Append(now, entry);
    }

    public string Write(RecoveredCrash crash)
    {
        var entry = Header(crash.EndedUtc, crash.Version, crash.Source)
            .AppendLine($"Error: {crash.Error.Headline}");
        foreach (var line in crash.Error.Lines)
            entry.AppendLine(line);
        entry.AppendLine($"--- The last {crash.LogLines.Count} log lines of that run ---");
        foreach (var line in crash.LogLines)
            entry.AppendLine(line);
        return Append(crash.EndedUtc, entry.AppendLine());
    }

    private StringBuilder Header(DateTime utc, string version, string source) => new StringBuilder()
        .AppendLine("=== Sholto crash ===")
        .AppendLine($"Time (UTC): {utc.ToString("O", CultureInfo.InvariantCulture)}")
        .AppendLine($"Version: {version}")
        .AppendLine($"Source: {source}");

    private string Append(DateTime utc, StringBuilder entry)
    {
        var folder = _locator.LogsFolder;
        Directory.CreateDirectory(folder);
        var path = Path.GetFullPath(Path.Combine(folder,
            $"crash-{utc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.log"));
        File.AppendAllText(path, entry.ToString(), Encoding.UTF8);
        return path;
    }
}
