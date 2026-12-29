namespace Sholto.App.ProblemReports;

/// <summary>See <see cref="IProblemReportFiles"/>. Takes only the kinds of log it is given, straight from the logs folder,
/// so no database, music file or anything else can get into a report.</summary>
public sealed class ProblemReportFiles(string logsFolder, IReadOnlyList<LogFileKind> kinds) : IProblemReportFiles
{
    private readonly string _logsFolder = logsFolder;
    private readonly IReadOnlyList<LogFileKind> _kinds = kinds;

    public IReadOnlyList<string> Pick()
    {
        if (!Directory.Exists(_logsFolder))
            return [];
        return
        [
            .. _kinds.SelectMany(kind => Directory.EnumerateFiles(_logsFolder, kind.Pattern)
                .Order(StringComparer.Ordinal)
                .TakeLast(kind.Newest)),
        ];
    }
}
