using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio.Tests;

public class StemAnalysisStageGateTests
{
    private static readonly TimeSpan SignalCap = TimeSpan.FromSeconds(30);

    [Theory]
    [InlineData(StemDevice.Cuda, true)]
    [InlineData(StemDevice.Cpu, false)]
    public async Task Overlap_is_allowed_only_on_cuda(StemDevice device, bool expected)
    {
        var stage = Stage(new GatedStemStep(), device);

        Assert.Equal(expected, await stage.CanOverlapBasicAnalysisAsync());
    }

    [Fact]
    public async Task A_second_decks_the_stem_worker_waits_for_the_first_to_finish()
    {
        var step = new GatedStemStep();
        var gate = new SemaphoreStemGate();
        var deckA = Stage(step, StemDevice.Cuda, gate);
        var deckB = Stage(step, StemDevice.Cuda, gate);

        var runA = Task.Run(() => deckA.RunAsync(Track("/a.mp3")));
        await step.WhenStarted("/a.mp3").WaitAsync(SignalCap);
        var runB = Task.Run(() => deckB.RunAsync(Track("/b.mp3")));
        await Task.Delay(300);
        Assert.False(step.Started("/b.mp3"));

        step.Release("/a.mp3");
        await step.WhenStarted("/b.mp3").WaitAsync(SignalCap);
        Assert.Equal(1, step.MaxConcurrent);

        step.Release("/b.mp3");
        await Task.WhenAll(runA, runB);
    }

    [Fact]
    public async Task A_cancelled_wait_for_the_gate_does_not_start_the_stem_worker()
    {
        var step = new GatedStemStep();
        var gate = new SemaphoreStemGate();
        var deckA = Stage(step, StemDevice.Cuda, gate);
        var deckB = Stage(step, StemDevice.Cuda, gate);
        var runA = Task.Run(() => deckA.RunAsync(Track("/a.mp3")));
        await step.WhenStarted("/a.mp3").WaitAsync(SignalCap);

        using var cts = new CancellationTokenSource();
        var runB = Task.Run(() => deckB.RunAsync(Track("/b.mp3"), cts.Token));
        await Task.Delay(100);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => runB);
        Assert.False(step.Started("/b.mp3"));
        step.Release("/a.mp3");
        await runA;
    }

    [Fact]
    public void Completing_the_stem_worker_starts_loading_at_zero()
    {
        var reporter = new AnalysisReporter(Array.Empty<string>());
        const string path = "/a.mp3";

        new StemLoadingReporter(reporter).Complete(path, AnalysisSteps.Stems, "ok");

        var step = reporter.ReportFor(path).GetOrCreate(AnalysisSteps.Stems);
        Assert.Equal(AnalysisState.Running, step.State);
        Assert.Equal(0.0, step.Progress);
        Assert.Equal(AnalysisSteps.StemsLoadingMessage, step.Message);
    }

    [Fact]
    public async Task Stem_decode_reports_its_progress_through_the_loading_message()
    {
        var step = new GatedStemStep();
        var reporter = new AnalysisReporter(Array.Empty<string>());
        const string path = "/a.mp3";
        var seen = new ConcurrentBag<(double Progress, string? Message)>();
        var status = reporter.ReportFor(path).GetOrCreate(AnalysisSteps.Stems);
        status.PropertyChanged += (_, _) => seen.Add((status.Progress, status.Message));
        var stage = Stage(step, StemDevice.Cuda, decoder: new ProgressStemDecoder(), reporter: reporter);

        var run = Task.Run(() => stage.RunAsync(Track(path)));
        await step.WhenStarted(path).WaitAsync(SignalCap);
        step.Release(path);
        await run;

        Assert.Contains(seen, s => s.Progress == 0.5 && s.Message == AnalysisSteps.StemsLoadingMessage);
    }

    private static DecodedTrack Track(string path) => new(path, new float[8], 48000, 2);

    private static StemAnalysisStage Stage(IStemAnalysisStep step, StemDevice device, IStemGate? gate = null,
        IStemDecoder? decoder = null, IAnalysisReporter? reporter = null) =>
        new(step, decoder ?? new SilentStemDecoder(),
            new WaveformPeakAnalyzer(
                new WaveformBandSplitterFactory(new BiquadFactory(), Options.Create(new WaveformBandOptions()))),
            new VocalRegionAnalyzer(Options.Create(new VocalRegionOptions()), new VocalRegionMeter(Options.Create(new VocalRegionOptions())), new RecordingLogFactory().Create("Deck")), reporter ?? new AnalysisReporter(Array.Empty<string>()),
            new FixedStemDevice(device), gate ?? new SemaphoreStemGate());

    private sealed class SilentStemDecoder : IStemDecoder
    {
        public Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default, Action<double>? progress = null) =>
            Task.FromResult(new StemSamples([], [], [], []));
    }

    private sealed class ProgressStemDecoder : IStemDecoder
    {
        public Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default, Action<double>? progress = null)
        {
            progress?.Invoke(0.5);
            return Task.FromResult(new StemSamples([], [], [], []));
        }
    }
}
