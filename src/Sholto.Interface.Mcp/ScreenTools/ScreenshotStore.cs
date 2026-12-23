using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Interface.Mcp.Files;

namespace Sholto.Interface.Mcp.ScreenTools;

/// <summary>Screenshots in a private folder beside the socket, named by the UTC time they were taken, so that their names
/// sort by age. Only files with the screenshots' own name pattern are ever deleted.</summary>
public sealed class ScreenshotStore(IOptions<McpOptions> options, TimeProvider time) : IScreenshotStore
{
    private const string Extension = ".png";
    private const string StampFormat = "yyyyMMdd-HHmmss-fffffff";
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private readonly McpOptions _options = options.Value;
    private readonly TimeProvider _time = time;
    private readonly Lock _gate = new();

    public string Save(ReadOnlyMemory<byte> png)
    {
        // One at a time: two calls at once must neither take the same name nor delete the same old file.
        lock (_gate)
        {
            var folder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_options.SocketPath))!, _options.ScreenshotFolder);
            new DirectoryInfo(folder).EnsurePrivate();
            var path = FreePath(folder);
            Write(path, png.Span);
            DeleteOldest(folder, path);
            return path;
        }
    }

    private string FreePath(string folder)
    {
        for (var at = _time.GetUtcNow(); ; at = at.AddTicks(1))
        {
            var path = Path.Combine(folder, _options.ScreenshotPrefix + at.ToString(StampFormat, CultureInfo.InvariantCulture) + Extension);
            if (!File.Exists(path)) return path;
        }
    }

    private void Write(string path, ReadOnlySpan<byte> png)
    {
        var how = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) how.UnixCreateMode = PrivateFile;
        using var file = new FileStream(path, how);
        file.Write(png);
    }

    /// <summary>The new file always stays, even if the clock was set back and older names sort after it.</summary>
    private void DeleteOldest(string folder, string newest)
    {
        var older = Directory.GetFiles(folder, _options.ScreenshotPrefix + "*" + Extension)
            .Where(path => path != newest)
            .OrderByDescending(path => path, StringComparer.Ordinal)
            .Skip(Math.Max(0, _options.ScreenshotsKept - 1));
        foreach (var path in older) File.Delete(path);
    }
}
