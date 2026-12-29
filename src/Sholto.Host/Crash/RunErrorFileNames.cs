using System.Globalization;

namespace Sholto.Host.Crash;

/// <summary><c>errors-&lt;UTC start&gt;-&lt;process&gt;.log</c> while a run lasts, <c>….closed.log</c> once it has
/// closed normally.</summary>
public sealed class RunErrorFileNames : IRunErrorFileNames
{
    private const string Prefix = "errors-";
    private const string Extension = ".log";
    private const string ClosedExtension = ".closed.log";
    private const string PendingPrefix = ".new-";
    private const string StartFormat = "yyyyMMdd'T'HHmmssfff'Z'";

    public string SearchPattern => Prefix + "*" + Extension;

    public string NameOf(RunErrorFile run) => string.Create(CultureInfo.InvariantCulture,
        $"{Prefix}{run.StartedUtc.ToString(StartFormat, CultureInfo.InvariantCulture)}-{run.ProcessId}{(run.ClosedNormally ? ClosedExtension : Extension)}");

    public string PendingNameOf(RunErrorFile run) => PendingPrefix + NameOf(run);

    public bool TryRead(string path, out RunErrorFile run)
    {
        run = default;
        var name = Path.GetFileName(path);
        var closed = name.EndsWith(ClosedExtension, StringComparison.Ordinal);
        var extension = closed ? ClosedExtension : Extension;
        if (!name.StartsWith(Prefix, StringComparison.Ordinal) || !name.EndsWith(extension, StringComparison.Ordinal)
            || name.Length <= Prefix.Length + extension.Length)
            return false;
        var parts = name[Prefix.Length..^extension.Length].Split('-');
        if (parts.Length != 2
            || !DateTime.TryParseExact(parts[0], StartFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var started)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var process))
            return false;
        run = new RunErrorFile(started, process, closed);
        return true;
    }
}
