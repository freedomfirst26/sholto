using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Desk bug 2026-12-20: with Magnalock on and a deck LOOPING, the maintainer could not shift its phase against the
/// other deck: the nudge did not stick. On two real decks with stems (<see cref="LoopNudgeRig"/>, both on the same
/// 175 BPM track at 0.98x), BEAT SYNC locks deck 2 to deck 1, a loop starts on one of them, and the side ring nudges
/// deck 2 by 20 ms. The nudge must move deck 2's offset from deck 1, stay moved over several loop wraps with the lock
/// still on, and after the loop ends the lock must hold that new offset, never snapping it back, with one lock line in all.</summary>
public sealed class MagnalockLoopNudgeTests
{
    private const int Ticks = 16;
    private const long NudgeFrames = (long)(Ticks * 0.00125 * LoopNudgeRig.Rate);   // ScratchOptions.SideRingSecsPerTick
    private const long ToleranceFrames = 48;      // 1 ms
    private const long HoldToleranceFrames = 96;  // 2 ms: the held lock steers by rate, it does not seek

    [Theory]
    [InlineData(2, 4, false)]
    [InlineData(2, 4, true)]
    [InlineData(2, 1, false)]
    [InlineData(1, 4, false)]
    [InlineData(1, 1, true)]
    public void A_nudge_inside_a_loop_sticks_and_becomes_the_held_offset(int loopDeck, int bars, bool keyLock)
    {
        using var rig = new LoopNudgeRig(withMagnet: true);
        rig.StartBoth(5.0, keyLock, speed: 0.98);
        rig.RenderDesk(0.5);
        Assert.True(rig.Magnet.SyncTo(1));
        rig.RenderDesk(0.5);
        var looping = loopDeck == 1 ? rig.Deck1 : rig.Deck2;
        looping.EnableBeatLoop(bars);
        Assert.NotNull(looping.ActiveLoop);
        long period = (long)Math.Round(bars * 4 * 60.0 / LoopNudgeRig.Bpm * LoopNudgeRig.Rate);
        rig.RenderDesk(2.0);
        Assert.True(rig.Magnet.IsLocked, "the lock holds through the loop");
        long before = rig.Offset(period);

        rig.SideRing(Ticks);
        long moved = Wrap(rig.Offset(period) - before, period);
        Assert.True(Math.Abs(moved - NudgeFrames) <= ToleranceFrames, $"moved {moved} frames, wanted {NudgeFrames}");

        // Several loop wraps later the nudge is still there, and so is the lock.
        int unlockedFrames = 0;
        rig.RenderDesk(4 * period / (double)LoopNudgeRig.Rate + 0.3, onFrame: () => { if (!rig.Magnet.IsLocked) unlockedFrames++; });
        long held = Wrap(rig.Offset(period) - before, period);
        Assert.True(Math.Abs(held - moved) <= ToleranceFrames, $"in the loop: moved {moved}, held {held}");
        Assert.Equal(0, unlockedFrames);

        // (The 40 s test track leaves room for all of this from 5 s in, the unlooped deck included.)
        // Out of the loop: the lock keeps the nudged offset (no snap back to 0) for the next 5 s.
        looping.ExitLoop();
        rig.RenderDesk(5.0, onFrame: () => { if (!rig.Magnet.IsLocked) unlockedFrames++; });
        long after = Wrap(rig.Offset(period) - before, period);
        Assert.True(Math.Abs(after - moved) <= HoldToleranceFrames, $"after the loop: moved {moved}, now {after}");
        Assert.Equal(0, unlockedFrames);
        Assert.Equal(1, rig.Snaps + rig.Logs.Lines.Count(l => l.Message.StartsWith("lock:")));
    }

    private static long Wrap(long frames, long period)
    {
        long d = frames % period;
        if (d < 0) d += period;
        if (d >= period / 2) d -= period;
        return d;
    }
}
