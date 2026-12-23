using Sholto.Data.Analysis;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Library;

/// <summary>Keeps every <see cref="TrackListAnalysisProgressChanged"/> it is published, and completes
/// <see cref="Finished"/> with the first event whose Running is false.</summary>
internal sealed class RecordingProgressEvents : IEventPublisher
{
    public List<TrackListAnalysisProgressChanged> Events { get; } = [];

    public TaskCompletionSource<TrackListAnalysisProgressChanged> Finished { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Publish<T>(in T e) where T : struct, IEvent
    {
        if (e is not TrackListAnalysisProgressChanged progress) return;
        lock (Events) Events.Add(progress);
        if (!progress.Running) Finished.TrySetResult(progress);
    }
}
