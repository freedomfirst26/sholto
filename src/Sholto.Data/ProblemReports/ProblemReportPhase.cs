namespace Sholto.Data.ProblemReports;

/// <summary>Where a problem report stands. <see cref="Saved"/> and <see cref="Failed"/> are the two endings.</summary>
public enum ProblemReportPhase
{
    Saving,
    Saved,
    Failed,
}
