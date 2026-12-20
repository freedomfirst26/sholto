using System.Globalization;
using Microsoft.Extensions.Options;

namespace Sholto.Host;

/// <summary>Keeps the last <see cref="LogFileOptions.RetentionDays"/> UTC days of <c>sholto-&lt;yyyy-MM-dd&gt;.log</c>
/// files and deletes older ones, going by the date in the name. Crash logs and any other file are left alone; a file
/// that cannot be deleted (open elsewhere) is skipped until the next start.</summary>
public sealed class LogFileRetention(ICrashLogLocator logsFolder, TimeProvider time, IOptions<LogFileOptions> options)
    : ILogFileRetention
{
    private readonly string _folder = logsFolder.LogsFolder;
    private readonly TimeProvider _time = time;
    private readonly int _retentionDays = options.Value.RetentionDays;

    public void Prune()
    {
        if (!Directory.Exists(_folder))
            return;
        var oldestKept = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime).AddDays(-(_retentionDays - 1));
        foreach (var path in Directory.EnumerateFiles(_folder, "sholto-*.log"))
        {
            var name = Path.GetFileNameWithoutExtension(path)["sholto-".Length..];
            if (!DateOnly.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date >= oldestKept)
                continue;
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
