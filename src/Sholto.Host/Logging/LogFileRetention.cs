using Microsoft.Extensions.Options;
using Sholto.Host.Crash;

namespace Sholto.Host.Logging;

/// <summary>Keeps the last <see cref="LogFileOptions.RetentionDays"/> UTC days of <c>sholto-&lt;yyyy-MM-dd&gt;.log</c>
/// files and deletes older ones, going by the date in the name. Crash logs and any other file are left alone; a file
/// that cannot be deleted (open elsewhere) is skipped until the next start.</summary>
public sealed class LogFileRetention(ICrashLogLocator logsFolder, TimeProvider time, IDailyLogNames names, IOptions<LogFileOptions> options)
{
    private readonly string _folder = logsFolder.LogsFolder;
    private readonly TimeProvider _time = time;
    private readonly IDailyLogNames _names = names;
    private readonly int _retentionDays = options.Value.RetentionDays;

    public void Prune()
    {
        if (!Directory.Exists(_folder))
            return;
        var oldestKept = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime).AddDays(-(_retentionDays - 1));
        foreach (var path in Directory.EnumerateFiles(_folder, _names.SearchPattern))
        {
            if (!_names.TryReadDate(path, out var date) || date >= oldestKept)
                continue;
            try { File.Delete(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
