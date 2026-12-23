using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Stems;

namespace Sholto.App.Audio.Tests.Loading;

public class TrackAnalysisRunStemSchedulingTests
{
    private const string TrackA = "/music/a.mp3";
    private static readonly TimeSpan SignalCap = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task On_cuda_stems_start_before_basic_analysis_completes()
    {
        var rig = new TrackAnalysisRunRig(stemsOverlap: true);

        rig.Load(TrackA);

        // Basic is still gated once both have started, so stems really started before basic completed.
        await rig.Pipeline.StemsStarted(TrackA).WaitAsync(SignalCap);
        await rig.Pipeline.BasicStarted(TrackA).WaitAsync(SignalCap);
        rig.Pipeline.CompleteAll(TrackA, bpm: 120);
        await rig.SettleUntil(() => rig.DetectedBasic.Count == 1 && rig.StemsReady.Count == 1);
        Assert.Single(rig.DetectedBasic);
        Assert.Single(rig.StemsReady);
    }

    [Fact]
    public async Task On_cpu_stems_start_only_after_basic_analysis_completes()
    {
        var rig = new TrackAnalysisRunRig(stemsOverlap: false);

        rig.Load(TrackA);
        await rig.Pipeline.BasicStarted(TrackA).WaitAsync(SignalCap);
        await Task.Delay(300);
        Assert.False(rig.Pipeline.StemsRequested(TrackA));

        rig.Pipeline.CompleteBasicAndKey(TrackA, bpm: 120);
        await rig.Pipeline.StemsStarted(TrackA).WaitAsync(SignalCap);
        await rig.Settle();
    }

    [Fact]
    public async Task On_cuda_a_superseded_load_still_drops_the_old_tracks_results_and_cancels_its_stems()
    {
        const string trackB = "/music/b.mp3";
        var rig = new TrackAnalysisRunRig(stemsOverlap: true);
        rig.Load(TrackA);
        await rig.Pipeline.StemsStarted(TrackA).WaitAsync(SignalCap);

        rig.Load(trackB);
        rig.Pipeline.CompleteAll(TrackA, bpm: 123);
        await rig.Settle();

        Assert.True(rig.Pipeline.StemToken(TrackA).IsCancellationRequested);
        Assert.Empty(rig.DetectedBasic);
        Assert.Empty(rig.StemsReady);
    }

    [Fact]
    public async Task The_key_is_applied_as_soon_as_it_is_ready_without_waiting_for_the_beat_grid()
    {
        var rig = new TrackAnalysisRunRig();
        rig.Load(TrackA);
        await rig.Pipeline.BasicStarted(TrackA).WaitAsync(SignalCap);

        rig.Pipeline.CompleteKey(TrackA);
        await rig.SettleUntil(() => rig.Run.Analysis.Get<KeyAnalysis>() is not null);

        Assert.NotNull(rig.Run.Analysis.Get<KeyAnalysis>());
        Assert.Null(rig.Run.Analysis.Basic);
        Assert.Empty(rig.DetectedBasic);
        rig.Pipeline.CompleteBasic(TrackA, bpm: 120);
        await rig.Settle();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Without_the_stem_worker_a_deck_still_plays_stems_that_are_on_disk(bool onDisk)
    {
        var rig = new TrackAnalysisRunRig();
        rig.Pipeline.IsAvailable = false;
        rig.Pipeline.HasStemsOnDisk = onDisk;

        rig.Load(TrackA);
        rig.Pipeline.CompleteAll(TrackA, bpm: 120);
        await rig.SettleUntil(() => rig.DetectedBasic.Count == 1 && rig.StemsReady.Count == (onDisk ? 1 : 0));
        await rig.Settle();

        Assert.Equal(onDisk ? StemsState.Ready : StemsState.NotInstalled, rig.Run.Analysis.Get<StemsStatus>()!.State);
        Assert.Equal(onDisk ? 1 : 0, rig.StemsReady.Count);
    }

    [Fact]
    public async Task Stems_reach_stem_mode_summing_to_the_loaded_track()
    {
        var rig = new TrackAnalysisRunRig(stemsOverlap: true);
        float[] mixture = [0.1f, -0.2f, 0.3f, -0.4f, 0.5f, -0.6f, 0.7f, -0.8f];
        float[] Quarter() => Enumerable.Repeat(0.05f, 8).ToArray();

        rig.Load(TrackA, mixture);
        await rig.Pipeline.StemsStarted(TrackA).WaitAsync(SignalCap);
        rig.Pipeline.CompleteAll(TrackA, bpm: 120, new StemSamples(Quarter(), Quarter(), Quarter(), Quarter()));
        await rig.SettleUntil(() => rig.StemsReady.Count == 1);

        var s = rig.StemsReady[0];
        for (int i = 0; i < mixture.Length; i++)
            Assert.Equal(mixture[i], s.Drums.Span[i] + s.Vocals.Span[i] + s.Bass.Span[i] + s.Other.Span[i], 1e-6f);
    }
}
