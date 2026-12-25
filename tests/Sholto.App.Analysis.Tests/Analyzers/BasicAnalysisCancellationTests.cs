using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stages;

namespace Sholto.App.Analysis.Tests.Analyzers;

public class BasicAnalysisCancellationTests
{
    /// <summary>A beat analyser that waits until its token is cancelled.</summary>
    private sealed class CancellableBeatStep : IBeatAnalyzer
    {
        public volatile bool Started;

        public async Task<DetectedBeats> AnalyzeAsync(DecodedTrack track, CancellationToken ct = default)
        {
            Started = true;
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("unreachable");
        }
    }

    private static BasicAnalysisStage Stage(IAnalysisReporter reporter) => new(
        new CancellableBeatStep(), new RecordingPeakAnalyzer(() => true), new FakeDetailAnalyzer(), new BeatgridAnalyzer(new BeatgridFactory(), new BeatTempoFitter(Microsoft.Extensions.Options.Options.Create(new BeatFitOptions())), new GridHealthFactory(Microsoft.Extensions.Options.Options.Create(new GridHealthOptions()))), reporter, new Sholto.App.Analysis.Analyzers.Loudness.LoudnessAnalyzer(), new Sholto.App.Analysis.Scheduling.PoolBackgroundWork());

    [Fact]
    public void A_request_given_up_before_its_track_was_decoded_does_not_leave_the_track_analysing()
    {
        const string path = "/music/a.mp3";
        var reporter = new AnalysisReporter(new[] { AnalysisSteps.Beats });
        using var cts = new CancellationTokenSource();
        Stage(reporter).Begin(path, cts.Token);
        Assert.True(reporter.ReportFor(path).IsBusy);

        cts.Cancel();   // another track was loaded, or this one could not be decoded: nobody will complete the request

        Assert.False(reporter.ReportFor(path).IsBusy);
        Assert.Equal(AnalysisState.NotStarted, reporter.ReportFor(path).Steps[AnalysisSteps.Beats].State);
    }

    [Fact]
    public void A_request_begun_after_its_load_was_already_replaced_does_not_leave_the_track_analysing()
    {
        const string path = "/music/a.mp3";
        var reporter = new AnalysisReporter(new[] { AnalysisSteps.Beats });

        // The lookup in the database came back too late: the token is cancelled before the stage is asked.
        Stage(reporter).Begin(path, new CancellationToken(canceled: true));

        Assert.False(reporter.ReportFor(path).IsBusy);
    }

    [Fact]
    public async Task A_cancelled_run_does_not_mark_the_track_as_failed()
    {
        const string path = "/music/a.mp3";
        var reporter = new AnalysisReporter(new[] { AnalysisSteps.Beats });
        var beats = new CancellableBeatStep();
        var peaks = new RecordingPeakAnalyzer(() => beats.Started);
        var stage = new BasicAnalysisStage(
            beats, peaks, new FakeDetailAnalyzer(), new BeatgridAnalyzer(new BeatgridFactory(), new BeatTempoFitter(Microsoft.Extensions.Options.Options.Create(new BeatFitOptions())), new GridHealthFactory(Microsoft.Extensions.Options.Options.Create(new GridHealthOptions()))), reporter, new Sholto.App.Analysis.Analyzers.Loudness.LoudnessAnalyzer(), new Sholto.App.Analysis.Scheduling.PoolBackgroundWork());
        using var cts = new CancellationTokenSource();

        var request = stage.Begin(path, cts.Token);
        var run = request.CompleteAsync(new DecodedTrack(path, new float[4096], 48000, 2));
        Assert.True(SpinWait.SpinUntil(() => beats.Started, 5000), "the beat step never started");

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        var report = reporter.ReportFor(path);
        Assert.False(report.HasFailure);
        Assert.False(report.HasRequiredFailure);
        Assert.False(report.Steps[AnalysisSteps.Beats].State == AnalysisState.Running);
        Assert.Equal(AnalysisState.NotStarted, report.Steps[AnalysisSteps.Beats].State);
        Assert.False(report.IsBusy);
    }
}
