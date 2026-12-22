using Xunit;

namespace Sholto.App.Tests.Performance;

/// <summary>Desk log 2026-12-20: "[Magnet] snap: delta=0.0000s | refBpm=172.000 adjBpm=172.000" dozens of times in a
/// row, and one "+0.0200s" straight after by "-0.0200s". A lock is made once and held: over 10 s of 60 Hz frames, with
/// play positions that move only in 20 ms audio callbacks, and with those callbacks landing between the magnet's reads of
/// the two decks, there is one lock line and no seek after it.</summary>
public class MagnetHoldChurnTests
{
    private const int DeskPeriodFrames = 960;   // 20 ms at 48 kHz
    private const double FrameMs = 1000.0 / 60;

    /// <summary>A play position <paramref name="bars"/> bars plus <paramref name="offsetSec"/> into a <paramref name="bpm"/>
    /// grid (first beat at 0.5 s, as <see cref="PhaseDeckRig"/> builds it).</summary>
    private static double At(double bpm, int bars, double offsetSec = 0) => 0.5 + bars * 4 * 60.0 / bpm + offsetSec;

    private static void Run(MagnetSim s, double seconds)
    {
        for (double t = 0; t < seconds; t += FrameMs / 1000) s.Step(FrameMs);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Beat_sync_locks_once_and_holds_for_ten_seconds(bool callbackGrain, bool tear)
    {
        // A 174 BPM track synced to a 172 BPM one 13 ms out of phase: the follower's tempo is pulled to 172.
        var s = new MagnetSim(172, At(172, 20), 174, At(174, 14, 0.013)) { PeriodFrames = callbackGrain ? DeskPeriodFrames : 0, TearAtRead = tear ? 2 : 0 };
        Run(s, 0.3);
        Assert.True(s.M.SyncTo(1));
        int seeks = s.Seeks.Count;

        int unlockedFrames = 0;
        for (double t = 0; t < 10; t += FrameMs / 1000)
        {
            s.Step(FrameMs);
            if (!s.M.IsLocked) unlockedFrames++;
        }

        Assert.Equal(1, s.Locks);
        Assert.Equal(0, unlockedFrames);
        Assert.Equal(seeks, s.Seeks.Count);
        Assert.InRange(Math.Abs(s.ErrMs()), 0, 21);   // at most one audio period between reads
        // The follower runs at the leader's tempo, give or take the hold's inaudible nudge (at most 0.5 %).
        Assert.InRange(s.D2.Session.EffectiveBpm, 172 * 0.995, 172 * 1.005);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_centre_zone_lock_happens_once_and_holds(bool tear)
    {
        var s = new MagnetSim(172, At(172, 20), 172, At(172, 14, 0.004)) { PeriodFrames = DeskPeriodFrames, TearAtRead = tear ? 2 : 0 };
        Run(s, 10);

        Assert.True(s.M.IsLocked);
        Assert.Equal(1, s.Locks);
        Assert.True(s.Seeks.Count <= 1, string.Join(", ", s.Seeks));
    }

    public static TheoryData<int, int> TearPoints()
    {
        var data = new TheoryData<int, int>();
        for (int read = 1; read <= 10; read++)
        foreach (int relocks in new[] { 0, 2 })
            data.Add(read, relocks);
        return data;
    }

    [Theory]
    [MemberData(nameof(TearPoints))]
    public void A_callback_between_the_two_reads_is_never_snapped_as_a_twenty_ms_error(int tearAtRead, int relocks)
    {
        // In phase to the sample. Nearly every frame a 20 ms callback lands in the middle of the magnet's update, before
        // its n-th position read, so some reads see one deck a period (20 ms) ahead of the other. The centre zone locks
        // (and, after both decks are paused and played again, locks again): no lock may seek that phantom 20 ms.
        var s = new MagnetSim(172, At(172, 20), 172, At(172, 14)) { PeriodFrames = DeskPeriodFrames, TearAtRead = tearAtRead };
        Run(s, 2);
        for (int i = 0; i < relocks; i++)
        {
            ((Sholto.TestSupport.Decks.ScriptedPorts)s.D1.Ports).Spy.Pause();
            ((Sholto.TestSupport.Decks.ScriptedPorts)s.D2.Ports).Spy.Pause();
            Run(s, 0.1);
            Assert.False(s.M.IsLocked);
            ((Sholto.TestSupport.Decks.ScriptedPorts)s.D1.Ports).Spy.Play();
            ((Sholto.TestSupport.Decks.ScriptedPorts)s.D2.Ports).Spy.Play();
            Run(s, 2);
        }

        Assert.True(s.M.IsLocked);
        Assert.Equal(1 + relocks, s.Locks);
        Assert.All(s.Seeks, k => Assert.True(Math.Abs(k.sec) < 0.010, $"phantom seek {k.sec * 1000:F1} ms at {k.t:F3} s"));
    }

    [Fact]
    public void Only_a_real_move_is_logged_as_a_snap()
    {
        var s = new MagnetSim(172, At(172, 20), 172, At(172, 14));
        Assert.True(s.M.SyncTo(1));

        Assert.DoesNotContain(s.Logs.Lines, l => l.Message.StartsWith("snap:"));
        Assert.Contains(s.Logs.Lines, l => l.Message.StartsWith("lock: in phase"));
    }
}
