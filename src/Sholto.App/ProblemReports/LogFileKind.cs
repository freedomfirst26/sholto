namespace Sholto.App.ProblemReports;

/// <summary>One kind of file in the logs folder that a problem report takes: those matching <paramref name="Pattern"/>,
/// the last <paramref name="Newest"/> by name (each name carries its date).</summary>
public readonly record struct LogFileKind(string Pattern, int Newest);
