using Sholto.Data.Messaging;

namespace Sholto.Data.ProblemReports;

/// <summary>The problem report moved on. A fact, not state: a report from before a window opened is no news to it.
/// <para><paramref name="FilePath"/> is the zip's full path once <see cref="ProblemReportPhase.Saved"/>, null otherwise.
/// <paramref name="Error"/> says why it <see cref="ProblemReportPhase.Failed"/>, null otherwise.</para></summary>
public readonly record struct ProblemReportChanged(ProblemReportPhase Phase, string? FilePath, string? Error) : IEvent;
