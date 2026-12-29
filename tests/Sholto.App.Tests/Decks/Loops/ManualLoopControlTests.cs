using Sholto.App.Decks.Loops;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>Manual LOOP IN / LOOP OUT, RELOOP and the edge adjust on a real deck session at 120 BPM (a beat every
/// 0.5 s from 0 s) over a scripted loop engine.</summary>
public class ManualLoopControlTests
{
    private const int Deck = 0;
    private static readonly Origin TestOrigin = new("Test", "loop", "press");

    [Fact]
    public void InThenOut_EngagesSnappedLoop()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.1);
        rig.Control.PressIn(Deck);
        Assert.Equal(10.0, rig.LastEdit.PendingInSec!.Value, 6);

        rig.Park(12.05);
        rig.Control.PressOut(Deck);

        var (start, end, beats) = Assert.Single(rig.Recording.Engages);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(12.0, end, 6);
        Assert.Equal(4, beats);
    }

    [Fact]
    public void InAgain_MovesThePendingIn()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.1);
        rig.Control.PressIn(Deck);
        rig.Park(11.4);

        rig.Control.PressIn(Deck);

        Assert.Equal(11.5, rig.LastEdit.PendingInSec!.Value, 6);
    }

    [Fact]
    public void OutSnapsAtOrBeforeIn_TakesOneBeat()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(10.1);

        rig.Control.PressOut(Deck);

        var (start, end, beats) = Assert.Single(rig.Recording.Engages);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(10.5, end, 6);
        Assert.Equal(1, beats);
    }

    [Fact]
    public void OutBehindPlayhead_JumpsBackOneLength()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(12.02);

        rig.Control.PressOut(Deck);

        var (start, end, _) = Assert.Single(rig.Recording.Engages);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(12.0, end, 6);
        Assert.Equal(-2.0, Assert.Single(rig.Transport.Seeks), 6);
        Assert.Equal(10.02, rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void OutAheadOfPlayhead_DoesNotSeek()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(11.9);

        rig.Control.PressOut(Deck);

        Assert.Equal(12.0, Assert.Single(rig.Recording.Engages).EndSec, 6);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void OutWithoutIn_DoesNothing()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);

        rig.Control.PressOut(Deck);

        Assert.Empty(rig.Recording.Calls);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void Engaging_ClearsThePendingIn()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(12.2);

        rig.Control.PressOut(Deck);

        Assert.Null(rig.LastEdit.PendingInSec);
    }

    [Fact]
    public void NoStems_LeavesNoPendingIn()
    {
        var looping = new RefusingLooping();
        var rig = new ManualLoopRig(looping: looping);
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(12.2);

        rig.Control.PressOut(Deck);

        Assert.Equal(1, looping.EngageAttempts);
        Assert.Null(rig.LastEdit.PendingInSec);
        Assert.Equal(LoopEdge.None, rig.LastEdit.Adjusting);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void LoopEngagedElsewhere_ClearsThePendingIn()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);

        rig.Looping.EnableBeatLoop(4);   // the 4 BEAT button

        Assert.Null(rig.LastEdit.PendingInSec);
    }

    [Fact]
    public void InWhileLooping_MovesLoopIn()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 11.02);
        rig.RunLoop(10.0, 14.0);

        rig.Control.PressIn(Deck);

        var (start, end, beats) = Assert.Single(rig.Recording.Resizes);
        Assert.Equal(11.0, start, 6);
        Assert.Equal(14.0, end, 6);
        Assert.Equal(6, beats);
        Assert.Null(rig.LastEdit.PendingInSec);
    }

    [Fact]
    public void OutWhileLooping_MovesLoopOutAndJumpsBack()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.02);
        rig.RunLoop(10.0, 14.0);

        rig.Control.PressOut(Deck);

        var (start, end, beats) = Assert.Single(rig.Recording.Resizes);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(12.0, end, 6);
        Assert.Equal(4, beats);
        Assert.Equal(-2.0, Assert.Single(rig.Transport.Seeks), 6);
    }

    [Fact]
    public void OutWhileLooping_ShorterThanMin_Refused()
    {
        var rig = new ManualLoopRig(new ManualLoopOptions { SnapToBeat = false, MinLengthSec = 0.010 });
        rig.Load(ManualLoopRig.Alpha, 10.005);
        rig.RunLoop(10.0, 14.0);

        rig.Control.PressOut(Deck);

        Assert.Empty(rig.Recording.Resizes);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void InWhileLooping_AtTheLoopOut_Refused()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 14.1);
        rig.RunLoop(10.0, 14.0);

        rig.Control.PressIn(Deck);

        Assert.Empty(rig.Recording.Resizes);
    }

    [Fact]
    public void Reloop_ReengagesLastLoopAndSeeksToStart()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);
        rig.Park(11.9);
        rig.Control.PressOut(Deck);
        rig.Looping.ExitLoop();
        rig.Park(30.0);

        rig.Control.Reloop(Deck);

        Assert.Equal(2, rig.Recording.Engages.Count);
        var (start, end, beats) = rig.Recording.Engages[^1];
        Assert.Equal(10.0, start, 6);
        Assert.Equal(12.0, end, 6);
        Assert.Equal(4, beats);
        Assert.Equal(10.0, rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void Reloop_WhileLooping_SeeksToStart()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 13.0);
        rig.RunLoop(10.0, 14.0);

        rig.Control.Reloop(Deck);

        Assert.Empty(rig.Recording.Engages);
        Assert.Equal(-3.0, Assert.Single(rig.Transport.Seeks), 6);
    }

    [Fact]
    public void ReloopOrExit_WhileLooping_EndsTheLoopWithoutMoving()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 13.0);
        rig.RunLoop(10.0, 14.0);

        rig.Control.ReloopOrExit(Deck);

        Assert.Null(rig.Looping.ActiveLoop);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void ReloopOrExit_WithNoLoop_BringsTheLastOneBack()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 13.0);
        rig.RunLoop(10.0, 14.0);
        rig.Control.ReloopOrExit(Deck);

        rig.Control.ReloopOrExit(Deck);

        Assert.Equal((10.0, 14.0), (rig.Recording.Engages[^1].StartSec, rig.Recording.Engages[^1].EndSec));
    }

    [Fact]
    public void TheReloopCommand_ExitsOnlyWhenItSaysSo()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 13.0);
        rig.RunLoop(10.0, 14.0);
        var handlers = new ManualLoopCommandHandlers(rig.Control);

        handlers.Handle(new Reloop(Deck, TestOrigin));
        Assert.NotNull(rig.Looping.ActiveLoop);

        handlers.Handle(new Reloop(Deck, TestOrigin, ExitsRunningLoop: true));
        Assert.Null(rig.Looping.ActiveLoop);
    }

    [Fact]
    public void Reloop_AfterNewTrack_DoesNothing()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 13.0);
        rig.RunLoop(10.0, 14.0);
        rig.Looping.ExitLoop();
        rig.Load(ManualLoopRig.Bravo, 20.0);
        rig.Recording.Calls.Clear();

        rig.Control.Reloop(Deck);

        Assert.Empty(rig.Recording.Calls);
        Assert.Empty(rig.Transport.Seeks);
    }

    [Fact]
    public void NewTrack_ForgetsThePendingIn()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.0);
        rig.Control.PressIn(Deck);

        rig.Load(ManualLoopRig.Bravo, 20.0);

        Assert.Null(rig.LastEdit.PendingInSec);
    }

    [Fact]
    public void AdjustIn_JogMovesEdgeBy2msPerTick()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);
        rig.RunLoop(10.0, 14.0);
        Assert.False(rig.Control.TryAdjust(Deck, 5));

        rig.Control.ToggleAdjust(Deck, LoopEdge.In);
        Assert.Equal(LoopEdge.In, rig.LastEdit.Adjusting);
        Assert.True(rig.Control.IsAdjusting(Deck));

        Assert.True(rig.Control.TryAdjust(Deck, 5));
        var (start, end, beats) = Assert.Single(rig.Recording.Resizes);
        Assert.Equal(10.010, start, 6);
        Assert.Equal(14.0, end, 6);
        Assert.Null(beats);
    }

    [Fact]
    public void AdjustOut_JogMovesTheLoopOut()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);
        rig.RunLoop(10.0, 14.0);
        rig.Control.ToggleAdjust(Deck, LoopEdge.Out);

        rig.Control.TryAdjust(Deck, -3);

        var (start, end, _) = Assert.Single(rig.Recording.Resizes);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(13.994, end, 6);
    }

    [Fact]
    public void Adjust_SameChordEnds_OtherChordSwitches()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);
        rig.RunLoop(10.0, 14.0);

        rig.Control.ToggleAdjust(Deck, LoopEdge.In);
        rig.Control.ToggleAdjust(Deck, LoopEdge.Out);
        Assert.Equal(LoopEdge.Out, rig.LastEdit.Adjusting);

        rig.Control.ToggleAdjust(Deck, LoopEdge.Out);
        Assert.Equal(LoopEdge.None, rig.LastEdit.Adjusting);
        Assert.False(rig.Control.IsAdjusting(Deck));
    }

    [Fact]
    public void Adjust_WithoutALoop_DoesNothing()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);

        rig.Control.ToggleAdjust(Deck, LoopEdge.In);

        Assert.False(rig.Control.IsAdjusting(Deck));
    }

    [Fact]
    public void LoopExit_EndsAdjust()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.0);
        rig.Looping.EnableBeatLoop(1);
        rig.Control.ToggleAdjust(Deck, LoopEdge.Out);

        rig.Looping.EnableBeatLoop(1);   // the 4 BEAT/EXIT button: the loop ends

        Assert.Equal(LoopEdge.None, rig.LastEdit.Adjusting);
        Assert.False(rig.Control.TryAdjust(Deck, 1));
    }

    [Theory]
    [InlineData(false, true)]   // snap off
    [InlineData(true, false)]   // no grid to snap to
    public void WithoutSnapOrGrid_UsesRawPlayhead(bool snapToBeat, bool withGrid)
    {
        var rig = new ManualLoopRig(new ManualLoopOptions { SnapToBeat = snapToBeat });
        if (withGrid) rig.Load(ManualLoopRig.Alpha, 10.1);
        else rig.LoadWithoutGrid(ManualLoopRig.Alpha, 10.1);
        Assert.Equal(!withGrid, rig.Deck1.SectionGrid.IsEmpty);
        rig.Control.PressIn(Deck);
        rig.Park(11.93);

        rig.Control.PressOut(Deck);

        var (start, end, beats) = Assert.Single(rig.Recording.Engages);
        Assert.Equal(10.1, start, 3);
        Assert.Equal(11.93, end, 3);
        Assert.Null(beats);
    }

    [Fact]
    public void MoveEdge_SnapsTheDraggedEdge()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 11.0);
        rig.RunLoop(10.0, 14.0);

        rig.Control.MoveEdge(Deck, LoopEdge.Out, 15.1);

        var (start, end, beats) = Assert.Single(rig.Recording.Resizes);
        Assert.Equal(10.0, start, 6);
        Assert.Equal(15.0, end, 6);
        Assert.Equal(10, beats);
    }

    [Fact]
    public void Commands_ReachTheControl()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 10.1);
        var handlers = new ManualLoopCommandHandlers(rig.Control);

        handlers.Handle(new PressLoopIn(Deck, TestOrigin));
        rig.Park(12.2);
        handlers.Handle(new PressLoopOut(Deck, TestOrigin));

        Assert.Single(rig.Recording.Engages);
    }

    /// <summary>The audio thread carries a playing deck back into the loop itself (StemMixDataProvider.CarryIntoLoop).
    /// Whichever read of the play position that lands before, the deck goes back one loop length, not two.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void The_audio_thread_wrapping_during_the_press_does_not_jump_the_deck_back_twice(int wrapBeforeRead)
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, 12.02);
        rig.RunLoop(10.0, 14.0);
        rig.SetPlaying(true);
        int reads = 0;
        rig.OnPlayheadRead = () =>
        {
            // Only once the new loop-out (12.0) is in, and only once: 12.02 is carried to 10.02.
            if (rig.Recording.Resizes.Count == 1 && ++reads == wrapBeforeRead) rig.Park(10.02);
        };

        rig.Control.PressOut(Deck);
        while (reads < wrapBeforeRead) _ = rig.Deck1.PlaybackSeconds;   // the callback lands after the press instead

        Assert.Equal(10.02, rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void Loop_in_pressed_while_a_new_track_loads_leaves_nothing_on_the_new_track()
    {
        var rig = new ManualLoopRig();
        rig.Load(ManualLoopRig.Alpha, playheadSec: 10);
        rig.Deck1.BeginLoad(ManualLoopRig.Bravo);

        rig.Control.PressIn(0);
        rig.Deck1.LoadTrack(ManualLoopRig.Bravo, ManualLoopRig.Bravo.FilePath, []);
        rig.Park(20);
        rig.Control.PressOut(0);

        Assert.Null(rig.LastEdit.PendingInSec);
        Assert.Empty(rig.Recording.Engages);
    }
}
