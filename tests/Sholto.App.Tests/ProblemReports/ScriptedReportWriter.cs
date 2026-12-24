using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>Writes nothing: waits to be let go, then returns a path or fails.</summary>
internal sealed class ScriptedReportWriter(string? error = null) : IProblemReportWriter
{
    private readonly string? _error = error;

    public ManualResetEventSlim LetGo { get; } = new();

    public int Calls { get; private set; }

    public string Write()
    {
        Calls++;
        LetGo.Wait(TimeSpan.FromSeconds(10));
        return _error is null ? "/home/dj/Downloads/report.zip" : throw new IOException(_error);
    }
}
