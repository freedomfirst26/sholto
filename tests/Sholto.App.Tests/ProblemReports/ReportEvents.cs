using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>Keeps the published <see cref="ProblemReportChanged"/>s, from any thread, and can be awaited until the first
/// ending.</summary>
internal sealed class ReportEvents : IEventPublisher
{
    private readonly Lock _gate = new();
    private readonly List<ProblemReportChanged> _events = [];
    private readonly TaskCompletionSource _ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Publish<T>(in T e) where T : struct, IEvent
    {
        if (e is not ProblemReportChanged changed) return;
        lock (_gate) _events.Add(changed);
        if (changed.Phase != ProblemReportPhase.Saving) _ended.TrySetResult();
    }

    public IReadOnlyList<ProblemReportChanged> All()
    {
        lock (_gate) return [.. _events];
    }

    public Task Ended() => _ended.Task.WaitAsync(TimeSpan.FromSeconds(10));
}
