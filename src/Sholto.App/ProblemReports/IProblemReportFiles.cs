namespace Sholto.App.ProblemReports;

/// <summary>Picks the files a problem report is made of.</summary>
public interface IProblemReportFiles
{
    /// <summary>Full paths, oldest first within a kind. Empty when there are none.</summary>
    IReadOnlyList<string> Pick();
}
