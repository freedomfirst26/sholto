using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Performance;

/// <summary>A BPM chosen on purpose, with both decks playing and the magnet running: the follower is let go and stays at it,
/// the leader takes the follower along.</summary>
public class SetTempoBpmHandlerTests
{
    // A held lock nudges the follower by up to 0.5 % to keep it in phase.
    private const double HoldNudgeBpm = 0.7;

    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "tempo");

    private static void Set(MagnetSim s, int deck, double bpm) =>
        new SetTempoBpmHandler(new MagnetSimDecks(s.D1.Session, s.D2.Session), s.M).Handle(new SetTempoBpm(deck, bpm, Origin));

    /// <summary>Deck 2 (126 BPM) following deck 1 (128 BPM), in phase.</summary>
    private static MagnetSim Locked(bool magnalock = true)
    {
        var s = new MagnetSim(128, 30.0, 126, 20.3);
        if (!magnalock) s.Magnalock.Handle(new ToggleMagnalock(Origin));
        s.M.SyncTo(1);
        s.Run(1);
        Assert.True(s.M.IsLocked);
        Assert.Equal(128, s.D2.Session.EffectiveBpm, HoldNudgeBpm);
        return s;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_follower_lets_go_and_holds_its_new_tempo_and_a_fader_touch_does_not_jump_it(bool magnalock)
    {
        var s = Locked(magnalock);
        int seeks = s.Seeks.Count;

        Set(s, 1, 126.72);
        Assert.False(s.M.IsLocked);
        Assert.False(s.Links[^1].EndsWith("Locked"));
        s.Run(5);

        Assert.False(s.M.IsLocked);
        Assert.Equal(126.72, s.D2.Session.EffectiveBpm, 3);
        Assert.Equal(seeks, s.Seeks.Count);

        s.D2.Session.SetTempoPosition(0.8);
        s.Step();
        Assert.Equal(126.72, s.D2.Session.EffectiveBpm, 3);
    }

    // So close and in phase that the centre-zone snap would take the deck back within a moment.
    [Fact]
    public void A_tempo_a_thousandth_away_in_phase_is_not_snapped_back()
    {
        var s = Locked();
        int seeks = s.Seeks.Count;

        Set(s, 1, 127.872);
        s.Run(5);

        Assert.False(s.M.IsLocked);
        Assert.Equal(127.872, s.D2.Session.EffectiveBpm, 3);
        Assert.Equal(seeks, s.Seeks.Count);
    }

    [Fact]
    public void An_unlocked_deck_is_not_snapped_away_from_its_new_tempo_either()
    {
        var s = new MagnetSim(128, 30.0, 126, 30.0);

        Set(s, 1, 127.872);
        s.Run(5);

        Assert.False(s.M.IsLocked);
        Assert.Equal(127.872, s.D2.Session.EffectiveBpm, 3);
    }

    [Fact]
    public void Beat_sync_afterwards_locks_at_once()
    {
        var s = Locked();
        Set(s, 1, 126.72);
        s.Run(1);
        Assert.False(s.M.IsLocked);

        s.M.SyncTo(1);

        Assert.True(s.M.IsLocked);
        s.Run(1);
        Assert.True(s.M.IsLocked);
        Assert.Equal(128, s.D2.Session.EffectiveBpm, HoldNudgeBpm);
    }

    [Fact]
    public void A_jog_afterwards_lets_magnalock_snap_again()
    {
        var s = Locked();
        Set(s, 1, 127.872);
        s.Run(1);
        Assert.False(s.M.IsLocked);

        s.Jog(2, 0.003);
        s.Run(1);

        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void The_leader_keeps_the_lock_and_the_follower_goes_with_it()
    {
        var s = Locked();

        Set(s, 0, 130);
        s.Run(5);

        Assert.True(s.M.IsLocked);
        Assert.Equal(130, s.D1.Session.EffectiveBpm, 3);
        Assert.Equal(130, s.D2.Session.EffectiveBpm, HoldNudgeBpm);
    }

    [Fact]
    public void A_deck_set_while_the_other_is_stopped_still_snaps_when_the_other_starts()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.0);
        ((ScriptedPorts)s.D1.Ports).Spy.Pause();
        s.Step();

        Set(s, 1, 128.128);
        ((ScriptedPorts)s.D1.Ports).Spy.Play();
        s.Run(1);

        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void A_deck_with_no_analysed_tempo_leaves_the_magnet_alone()
    {
        var s = Locked();

        Set(s, 1, 0);

        Assert.True(s.M.IsLocked);
    }
}
