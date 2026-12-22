using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Bug 2026-12-20 (desk, DDJ-FLX4): with a loop running, the DJ paused the deck, pressed PLAY again,
/// and could not line it back up with the other deck: the jog wheel's nudge (side ring, the pitch bend of a playing
/// deck) and the platter did not move it. Replayed on two real decks with stems (<see cref="LoopNudgeRig"/>): both
/// play the same 175 BPM track in step at 0.98x; deck 2 may get a 4-bar beat-snap loop, a Magnalock (BEAT SYNC
/// before the loop) and a pause + resume, then one jog gesture. Its offset from deck 1, folded into the loop
/// period, must move by the gesture and stay moved over a full loop wrap, while the loop keeps its in and out.</summary>
public sealed class LoopNudgeMatrixTests
{
    private const int Bars = 4;
    private const int Ticks = 16;
    // Side ring: ScratchOptions.SideRingSecsPerTick (0.00125 s) per tick, the seek undamped (no magnet pull in a loop).
    private const long SideRingFrames = (long)(Ticks * 0.00125 * LoopNudgeRig.Rate);
    // Shift + top platter: TopPlatterSecsPerTick * ShiftSeekMultiplier (0.05 s) per tick.
    private const long ShiftSearchFrames = (long)(Ticks * 0.05 * 1.0 * LoopNudgeRig.Rate);
    private const long ToleranceFrames = 48;   // 1 ms

    public static TheoryData<string, bool, bool, bool, bool> Matrix()
    {
        var data = new TheoryData<string, bool, bool, bool, bool>();
        foreach (var gesture in new[] { "side-ring", "top-scrub", "shift-search" })
        foreach (bool loop in new[] { true, false })
        foreach (bool pause in new[] { true, false })
        foreach (bool magnet in new[] { true, false })
        foreach (bool keyLock in new[] { true, false })
            data.Add(gesture, loop, pause, magnet, keyLock);
        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void A_jog_gesture_moves_the_deck_and_it_stays_moved(string gesture, bool loop, bool pause, bool magnet, bool keyLock)
    {
        using var rig = new LoopNudgeRig(magnet);
        rig.StartBoth(10.0, keyLock, speed: 0.98);
        rig.Render(0.5);
        if (magnet) Assert.True(rig.Magnet.SyncTo(1));
        rig.Render(0.5);
        if (loop) rig.Deck2.EnableBeatLoop(Bars);
        var region = rig.Deck2.ActiveLoop;
        long period = (long)Math.Round(Bars * 4 * 60.0 / LoopNudgeRig.Bpm * LoopNudgeRig.Rate);
        rig.Render(2.0);
        if (pause)
        {
            rig.PauseDeck2();
            Assert.False(rig.Deck2.IsPlaying);
            rig.Render(0.7);
            rig.PlayDeck2();
            Assert.True(rig.Deck2.IsPlaying);
        }
        rig.Render(1.0);
        long before = rig.Offset(period);

        switch (gesture)
        {
            case "side-ring": rig.SideRing(Ticks); break;
            case "top-scrub": rig.TopScrub(Ticks); break;
            default: rig.ShiftSearch(Ticks); break;
        }
        long moved = Wrap(rig.Offset(period) - before, period);

        // A full loop period and more later (at least one wrap), the deck must still be where the gesture left it.
        rig.Render(period / (double)LoopNudgeRig.Rate + 0.5);
        long held = Wrap(rig.Offset(period) - before, period);

        string where = $"{gesture} loop={loop} pause={pause} magnet={magnet} keyLock={keyLock}: moved {moved} frames, held {held}";
        // Outside a loop Magnalock has its say: it damps a jog seek near the beat (by up to 90 %), and when the decks
        // were already locked in step, the jog release snaps a small nudge straight back onto the beat (the designed
        // Magnalock; here both decks play the same grid, so "on the beat" is where it started). A looping deck is
        // never eligible, so there the seek lands whole.
        bool damped = magnet && !loop;
        switch (gesture)
        {
            case "side-ring":
                AssertMoved(moved, SideRingFrames, damped, where);
                break;
            case "shift-search":
                AssertMoved(moved, ShiftSearchFrames, damped, where);
                break;
            default:
                // A hand on the platter turning slower than the record plays drags the deck back; how far depends on
                // the scratch physics. It must be a real move.
                Assert.True(Math.Abs(moved) > 20 * ToleranceFrames, where);
                break;
        }
        Assert.True(Math.Abs(held - moved) <= ToleranceFrames, where);

        Assert.Equal(region, rig.Deck2.ActiveLoop);
        if (region is { } r)
        {
            long pos = rig.Deck2.PositionFrames * 2;
            Assert.True(pos >= r.StartSample && pos < r.EndSample, $"{where}: playhead left the loop");
        }
    }

    [Theory]
    [InlineData(true, +1)]
    [InlineData(true, -1)]
    [InlineData(false, +1)]
    [InlineData(false, -1)]
    public void A_nudge_across_a_loop_edge_folds_into_the_loop(bool keyLock, int direction)
    {
        using var rig = new LoopNudgeRig(withMagnet: false);
        rig.StartBoth(10.0, keyLock, speed: 0.98);
        rig.Render(0.5);
        rig.Deck2.EnableBeatLoop(Bars);
        var loop = rig.Deck2.ActiveLoop!.Value;
        long period = loop.LengthSamples / 2;
        rig.Render(1.0);   // beat-snap may put loop-in a little ahead: play into the loop first
        AssertInside(rig, loop);
        rig.PauseDeck2();
        rig.PlayDeck2();
        // Ride to 10 ms before loop-out (forward nudge) or 5 ms past a wrap at loop-in (back nudge).
        long edge = direction > 0 ? loop.EndSample / 2 - LoopNudgeRig.Rate / 100 : loop.StartSample / 2 + LoopNudgeRig.Rate / 200;
        while (rig.Deck2.PositionFrames < edge || rig.Deck2.PositionFrames > edge + LoopNudgeRig.BufferFrames)
        {
            rig.Render(LoopNudgeRig.BufferFrames / (double)LoopNudgeRig.Rate);
            AssertInside(rig, loop);
        }
        long before = rig.Offset(period);

        // A quick flick: 16 ticks inside one frame, so the 20 ms seek lands at once, across the edge.
        var origin = new Sholto.Data.Messaging.Origin(Sholto.Data.Surface.InterfaceIds.Controller, "deck.jog", "jog.ring.turn");
        for (int i = 0; i < Ticks; i++)
            rig.Platter.Handle(new Sholto.Data.Decks.TurnPlatter(1, direction, Sholto.Data.Appearance.PlatterSurface.SideRing, false, origin));
        for (int i = 0; i < 2 * period / LoopNudgeRig.BufferFrames; i++)
        {
            rig.Render(LoopNudgeRig.BufferFrames / (double)LoopNudgeRig.Rate);
            AssertInside(rig, loop);
        }

        Assert.InRange(Wrap(rig.Offset(period) - before, period), direction * SideRingFrames - ToleranceFrames,
            direction * SideRingFrames + ToleranceFrames);
        Assert.Equal(loop, rig.Deck2.ActiveLoop);
    }

    private static void AssertInside(LoopNudgeRig rig, Sholto.App.Audio.Decks.LoopRegion loop)
    {
        long pos = rig.Deck2.PositionFrames * 2;
        Assert.True(pos >= loop.StartSample && pos < loop.EndSample,
            $"playhead {pos / 2.0 / LoopNudgeRig.Rate:F4} s outside loop {loop.StartSample / 2.0 / LoopNudgeRig.Rate:F4} → {loop.EndSample / 2.0 / LoopNudgeRig.Rate:F4} s");
    }

    private static void AssertMoved(long moved, long nominal, bool damped, string where)
    {
        if (damped) Assert.True(moved >= -ToleranceFrames && moved <= nominal + ToleranceFrames, where);
        else Assert.True(Math.Abs(moved - nominal) <= ToleranceFrames, where);
    }

    private static long Wrap(long frames, long period)
    {
        long d = frames % period;
        if (d < 0) d += period;
        if (d >= period / 2) d -= period;
        return d;
    }
}
