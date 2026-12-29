using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

public class ProblemReportOptionsTests
{
    [Fact]
    public void The_defaults()
    {
        var options = new ProblemReportOptions();

        Assert.Equal(7, options.DailyLogs);
        Assert.Equal(10, options.CrashLogs);
        Assert.Equal(5, options.ErrorOutputs);
        Assert.Equal(10, options.MaxLogMegabytes);
    }
}
