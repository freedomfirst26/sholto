using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>A scratch or backspin overrides an active loop's wrap while it lasts, then normal play resumes with the loop
/// still active when the playhead is still inside it. 120 BPM, a beat every 24000 frames, playhead on the beat at 1 s.</summary>
public class LoopWrapSuspendTests
{
    private const int Rate = 48000;
    private readonly StemMixDataProvider _stems = new(new StemSamples([], [], [], []), Rate, Options.Create(new LoopOptions()));
    private long _positionFrames = Rate;

    private DeckLooping MakeWithFourBeatLoop()
    {
        var analysis = new TrackAnalysis();
        var beats = Enumerable.Range(0, 80).Select(i => i * 0.5).ToArray();
        analysis.Set(new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        var looping = new DeckLooping(new RecordingDeckPlayback(() => _stems), () => analysis, () => _positionFrames, () => 40L * Rate,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));
        looping.EnableBeatLoop(1);
        Assert.NotNull(looping.ActiveLoop);
        return looping;
    }

    [Fact]
    public void While_scratching_the_provider_does_not_wrap_but_the_loop_stays_active()
    {
        var looping = MakeWithFourBeatLoop();

        looping.SetWrapSuspended(true);

        Assert.Null(_stems.ActiveLoop);
        Assert.NotNull(looping.ActiveLoop);
    }

    [Fact]
    public void Releasing_inside_the_loop_resumes_the_wrap()
    {
        var looping = MakeWithFourBeatLoop();
        var loop = looping.ActiveLoop;
        looping.SetWrapSuspended(true);
        _positionFrames = Rate + 24000; // one beat further in, still inside the 4-beat loop

        looping.SetWrapSuspended(false);

        Assert.Equal(loop, _stems.ActiveLoop);
        Assert.Equal(loop, looping.ActiveLoop);
    }

    [Fact]
    public void Releasing_outside_the_loop_exits_it_instead_of_yanking_playback_back()
    {
        var looping = MakeWithFourBeatLoop();
        looping.SetWrapSuspended(true);
        _positionFrames = 30L * Rate;

        looping.SetWrapSuspended(false);

        Assert.Null(looping.ActiveLoop);
        Assert.Null(_stems.ActiveLoop);
    }

    private void Change(DeckLooping looping, string how)
    {
        switch (how)
        {
            case "halve": looping.HalveLoop(); break;
            case "double": looping.DoubleLoop(); break;
            case "shift": looping.ShiftLoop(0.01); break;
            case "resize": looping.ResizeLoop(1, 2.5, 3); break;
        }
    }

    [Theory]
    [InlineData("halve")]
    [InlineData("double")]
    [InlineData("shift")]
    [InlineData("resize")]
    public void Changing_the_loop_while_scratching_does_not_switch_the_wrap_back_on_under_the_hand(string how)
    {
        var looping = MakeWithFourBeatLoop();
        var before = looping.ActiveLoop;
        looping.SetWrapSuspended(true);

        Change(looping, how);

        Assert.NotEqual(before, looping.ActiveLoop);
        Assert.Null(_stems.ActiveLoop);

        _positionFrames = 5 * Rate / 4;   // inside every one of them
        if (how == "halve") _positionFrames = Rate / 2;
        looping.SetWrapSuspended(false);

        Assert.NotNull(looping.ActiveLoop);
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);   // the release puts the changed loop in
    }

    [Fact]
    public void A_loop_started_while_scratching_wraps_only_once_the_hand_lets_go()
    {
        var looping = MakeWithFourBeatLoop();
        looping.ExitLoop();
        looping.SetWrapSuspended(true);

        looping.EnableBeatLoop(1);

        Assert.NotNull(looping.ActiveLoop);
        Assert.Null(_stems.ActiveLoop);

        looping.SetWrapSuspended(false);

        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
    }

    [Fact]
    public void A_loop_started_while_scratching_and_still_ahead_is_kept_for_the_playhead_to_run_into()
    {
        var looping = MakeWithFourBeatLoop();
        looping.ExitLoop();
        looping.SetWrapSuspended(true);
        looping.EngageLoop(4, 6, 4);
        _positionFrames = 3L * Rate;

        looping.SetWrapSuspended(false);

        Assert.NotNull(looping.ActiveLoop);
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
    }

    [Fact]
    public void Suspending_with_no_loop_does_nothing()
    {
        var looping = new DeckLooping(new RecordingDeckPlayback(() => _stems), () => new TrackAnalysis(), () => _positionFrames, () => 40L * Rate,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));

        looping.SetWrapSuspended(true);
        looping.SetWrapSuspended(false);

        Assert.Null(looping.ActiveLoop);
    }
}
