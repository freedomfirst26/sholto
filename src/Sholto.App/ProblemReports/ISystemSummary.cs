namespace Sholto.App.ProblemReports;

/// <summary>What Sholto runs on, in a few lines, for the log at start and for a problem report.</summary>
public interface ISystemSummary
{
    /// <summary>One fact per line. A fact that cannot be read is left out or says so; never throws.</summary>
    IReadOnlyList<string> Lines();
}
