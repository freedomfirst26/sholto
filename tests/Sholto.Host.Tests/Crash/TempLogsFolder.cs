using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>A logs folder of its own for one test, deleted afterwards.</summary>
internal sealed class TempLogsFolder : ICrashLogLocator, IDisposable
{
    public string LogsFolder { get; } = Path.Combine(Path.GetTempPath(), "sholto-errors-" + Guid.NewGuid().ToString("N"));

    public TempLogsFolder() => Directory.CreateDirectory(LogsFolder);

    public IReadOnlyList<string> Names() =>
        [.. Directory.GetFiles(LogsFolder).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal)];

    public string Write(string name, string text, DateTime? writtenUtc = null)
    {
        var path = Path.Combine(LogsFolder, name);
        File.WriteAllText(path, text);
        if (writtenUtc is { } at)
            File.SetLastWriteTimeUtc(path, at);
        return path;
    }

    public string Read(string name) => File.ReadAllText(Path.Combine(LogsFolder, name));

    public void Dispose()
    {
        if (Directory.Exists(LogsFolder))
            Directory.Delete(LogsFolder, recursive: true);
    }
}
