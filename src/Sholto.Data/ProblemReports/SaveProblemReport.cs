using Sholto.Data.Messaging;

namespace Sholto.Data.ProblemReports;

/// <summary>Write a problem report: one zip with the recent logs, the crash logs and a short description of the computer,
/// in a folder the DJ can find. Nothing is sent anywhere. Reported by <see cref="ProblemReportChanged"/>.</summary>
public readonly record struct SaveProblemReport(Origin Origin) : ICommand;
