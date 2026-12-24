using Sholto.App.ProblemReports;
using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>Saving is announced at once, its ending when it comes, and a second click meanwhile does nothing.</summary>
public class ProblemReportHandlerTests
{
    private readonly ReportEvents _events = new();

    private readonly SaveProblemReport _command = new(new Origin("test", "problem-report", "click"));

    private ProblemReportHandler Handler(ScriptedReportWriter writer) =>
        new(writer, _events, new ImmediateAppThread(), new RecordingLogFactory());

    [Fact]
    public async Task A_saved_report_is_announced_with_its_path()
    {
        var writer = new ScriptedReportWriter();
        var handler = Handler(writer);

        handler.Handle(_command);
        handler.Handle(_command);
        Assert.Equal([new ProblemReportChanged(ProblemReportPhase.Saving, null, null)], _events.All());
        writer.LetGo.Set();
        await _events.Ended();

        Assert.Equal(new ProblemReportChanged(ProblemReportPhase.Saved, "/home/dj/Downloads/report.zip", null), _events.All()[^1]);
        Assert.Equal(1, writer.Calls);
    }

    [Fact]
    public async Task A_failure_is_announced_with_its_reason_and_another_try_is_possible()
    {
        var writer = new ScriptedReportWriter("disk full");
        var handler = Handler(writer);
        writer.LetGo.Set();

        handler.Handle(_command);
        await _events.Ended();
        handler.Handle(_command);

        Assert.Equal(new ProblemReportChanged(ProblemReportPhase.Failed, null, "disk full"), _events.All()[1]);
        Assert.Equal(ProblemReportPhase.Saving, _events.All()[2].Phase);
    }
}
