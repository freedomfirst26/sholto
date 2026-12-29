using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Logging;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Tests.Stages;

public sealed class VocalSavingStemStageTests
{
    private const string SongPath = "/music/a.mp3";
    private const int WaitMs = 5000;
    private const int NothingMoreMs = 100;

    private readonly RecordingLog _log = new("Vocals");
    private readonly ScriptedVocalDetectionStore _store = new(() => Task.CompletedTask);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Regions_are_saved_once_for_the_song(bool fromDecodedTrack)
    {
        var analysis = Analysis(new VocalRegion(1, 2.5), new VocalRegion(8, 12));
        var inner = new ScriptedStemStage(Task.FromResult(analysis));
        using var cancel = new CancellationTokenSource();

        var result = await Run(new VocalSavingStemStage(inner, _store, _log), fromDecodedTrack, cancel.Token);

        Assert.Same(analysis, result);
        Assert.Equal((SongPath, 48000, 2, cancel.Token), Assert.Single(inner.Runs));
        WaitForPut(_store);
        await Task.Delay(NothingMoreMs, TestContext.Current.CancellationToken);
        var put = Assert.Single(_store.Puts);
        Assert.Equal(SongPath, put.FilePath);
        Assert.Equal(analysis.Vocals, put.Regions);
        Assert.Empty(_log.Lines);
    }

    [Fact]
    public async Task A_song_without_vocals_is_saved_as_an_empty_list()
    {
        await Run(new VocalSavingStemStage(new ScriptedStemStage(Task.FromResult(Analysis())), _store, _log));

        WaitForPut(_store);
        Assert.Empty(Assert.Single(_store.Puts).Regions);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_failed_save_is_logged_once_and_the_analysis_still_comes_back(bool throwsAtOnce)
    {
        var analysis = Analysis(new VocalRegion(1, 2));
        var store = new ScriptedVocalDetectionStore(() =>
            throwsAtOnce ? throw new IOException("disk full") : Task.FromException(new IOException("disk full")));

        var result = await Run(new VocalSavingStemStage(new ScriptedStemStage(Task.FromResult(analysis)), store, _log));

        Assert.Same(analysis, result);
        Assert.True(SpinWait.SpinUntil(() => _log.Lines.Count > 0, WaitMs), "the failed save was never logged");
        await Task.Delay(NothingMoreMs, TestContext.Current.CancellationToken);
        var line = Assert.Single(_log.Lines);
        Assert.Equal(LogLevel.Error, line.Level);
        Assert.Contains("a.mp3", line.Message);
        Assert.Contains("disk full", line.Message);
    }

    [Fact]
    public async Task The_caller_does_not_wait_for_a_save_that_blocks_its_thread()
    {
        using var gate = new ManualResetEventSlim();
        var store = new ScriptedVocalDetectionStore(() =>
        {
            gate.Wait(WaitMs * 2);
            return Task.CompletedTask;
        });
        var stage = new VocalSavingStemStage(new ScriptedStemStage(Task.FromResult(Analysis())), store, _log);

        try
        {
            await Task.Run(() => Run(stage)).WaitAsync(TimeSpan.FromMilliseconds(WaitMs), TestContext.Current.CancellationToken);
            WaitForPut(store);
        }
        finally
        {
            gate.Set();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cancelled_run_saves_nothing(bool fromDecodedTrack)
    {
        var inner = new ScriptedStemStage(Task.FromCanceled<StemAnalysis>(new CancellationToken(canceled: true)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Run(new VocalSavingStemStage(inner, _store, _log), fromDecodedTrack));

        await AssertNothingSaved();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_failed_run_saves_nothing(bool fromDecodedTrack)
    {
        var inner = new ScriptedStemStage(Task.FromException<StemAnalysis>(new InvalidOperationException("worker died")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Run(new VocalSavingStemStage(inner, _store, _log), fromDecodedTrack));

        await AssertNothingSaved();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Availability_and_overlap_come_from_the_inner_stage(bool answer)
    {
        var inner = new ScriptedStemStage(Task.FromResult(Analysis())) { IsAvailable = answer, CanOverlap = answer };
        var stage = new VocalSavingStemStage(inner, _store, _log);
        using var cancel = new CancellationTokenSource();

        Assert.Equal(answer, stage.IsAvailable);
        Assert.Equal(answer, await stage.CanOverlapBasicAnalysisAsync(cancel.Token));
        Assert.Equal(cancel.Token, inner.OverlapToken);
    }

    private Task<StemAnalysis> Run(VocalSavingStemStage stage, bool fromDecodedTrack = false, CancellationToken ct = default) =>
        fromDecodedTrack
            ? stage.RunAsync(new DecodedTrack(SongPath, new float[8], 48000, 2), ct)
            : stage.RunAsync(SongPath, 48000, 2, ct);

    private void WaitForPut(ScriptedVocalDetectionStore store) =>
        Assert.True(SpinWait.SpinUntil(() => store.Puts.Count > 0, WaitMs), "the vocals were never saved");

    private async Task AssertNothingSaved()
    {
        await Task.Delay(NothingMoreMs, TestContext.Current.CancellationToken);
        Assert.Empty(_store.Puts);
        Assert.Empty(_log.Lines);
    }

    private StemAnalysis Analysis(params VocalRegion[] vocals) =>
        new(new StemPaths("/stems/a"), new StemSamples(new float[2], new float[2], new float[2], new float[2]), vocals);
}
