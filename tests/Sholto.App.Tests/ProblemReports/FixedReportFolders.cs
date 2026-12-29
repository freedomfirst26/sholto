using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

internal sealed class FixedReportFolders(params string[] folders) : IReportFolders
{
    private readonly string[] _folders = folders;

    public IReadOnlyList<string> InOrder() => _folders;
}
