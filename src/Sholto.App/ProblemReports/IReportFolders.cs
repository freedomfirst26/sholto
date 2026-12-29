namespace Sholto.App.ProblemReports;

/// <summary>Where a problem report may be written.</summary>
public interface IReportFolders
{
    /// <summary>Existing folders, the best first.</summary>
    IReadOnlyList<string> InOrder();
}
