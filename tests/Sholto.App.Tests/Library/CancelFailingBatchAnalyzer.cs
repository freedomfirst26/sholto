using Sholto.App.Audio.BatchAnalysis;

namespace Sholto.App.Tests.Library;

/// <summary>Starts every path, then waits for the cancel and reports each as Failed, the way the real analyser
/// reports a track cut short by a cancel.</summary>
internal sealed class CancelFailingBatchAnalyzer : IBatchAnalyzer
{
    /// <summary>Set once the first track has started.</summary>
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task RunAsync(IReadOnlyList<string> paths, IProgress<BatchTrackProgress> progress, CancellationToken ct)
    {
        foreach (var path in paths) progress.Report(new BatchTrackProgress(path, BatchTrackState.Started));
        Started.TrySetResult();
        try { await Task.Delay(Timeout.Infinite, ct); }
        catch (OperationCanceledException) { }
        foreach (var path in paths) progress.Report(new BatchTrackProgress(path, BatchTrackState.Failed, "cancelled"));
        ct.ThrowIfCancellationRequested();
    }
}
