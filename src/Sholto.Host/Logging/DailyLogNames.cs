using System.Globalization;

namespace Sholto.Host.Logging;

public sealed class DailyLogNames : IDailyLogNames
{
    private const string Prefix = "sholto-";
    private const string Extension = ".log";
    private const string DateFormat = "yyyy-MM-dd";
    private const string StampFormat = DateFormat + "THH:mm:ss.fffZ";

    private const int StampLength = 24;

    public string SearchPattern => Prefix + "*" + Extension;

    public string Stamp(DateTime utc) => utc.ToString(StampFormat, CultureInfo.InvariantCulture);

    public string ProcessMark(int processId) => "#" + processId.ToString(CultureInfo.InvariantCulture);

    public bool IsStamped(string line) =>
        line.Length >= StampLength && line[StampLength - 1] == 'Z'
        && DateOnly.TryParseExact(line.AsSpan(0, DateFormat.Length), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    public string FileNameFor(string stampedLine) => Prefix + stampedLine[..DateFormat.Length] + Extension;

    public bool TryReadDate(string path, out DateOnly date) =>
        DateOnly.TryParseExact(Path.GetFileNameWithoutExtension(path)[Prefix.Length..], DateFormat,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
