using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;
using Sholto.Data.Timing;

namespace Sholto.App.ProblemReports;

/// <summary>Handles <see cref="SaveProblemReport"/>: the report is written off the app thread, one at a time, and
/// <see cref="ProblemReportChanged"/> says how it goes.</summary>
public sealed class ProblemReportHandler(IProblemReportWriter writer, IEventPublisher publisher, IAppThread appThread, ILogFactory logs)
    : ICommandHandler<SaveProblemReport>
{
    private readonly IProblemReportWriter _writer = writer;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = logs.Create("ProblemReport");
    private bool _saving;

    public void Handle(in SaveProblemReport command)
    {
        if (_saving)
            return;
        _saving = true;
        _publisher.Publish(new ProblemReportChanged(ProblemReportPhase.Saving, null, null));
        _ = Task.Run(Save);
    }

    private void Save()
    {
        ProblemReportChanged ending;
        try
        {
            ending = new ProblemReportChanged(ProblemReportPhase.Saved, _writer.Write(), null);
            _log.Info("saved");
        }
        catch (Exception e)
        {
            ending = new ProblemReportChanged(ProblemReportPhase.Failed, null, e.Message);
            _log.Error($"could not be saved: {e.Message}");
        }
        _appThread.Post(() =>
        {
            _saving = false;
            _publisher.Publish(ending);
        });
    }
}
