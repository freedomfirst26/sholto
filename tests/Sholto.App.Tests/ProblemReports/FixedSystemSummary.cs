using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

internal sealed class FixedSystemSummary(params string[] lines) : ISystemSummary
{
    private readonly string[] _lines = lines;

    public IReadOnlyList<string> Lines() => _lines;
}
