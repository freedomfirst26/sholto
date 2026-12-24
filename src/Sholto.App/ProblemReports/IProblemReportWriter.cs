namespace Sholto.App.ProblemReports;

/// <summary>Writes a problem report.</summary>
public interface IProblemReportWriter
{
    /// <summary>Writes the zip and returns its full path. Reads and writes files, so not on the app thread. Throws when no
    /// folder can take it.</summary>
    string Write();
}
