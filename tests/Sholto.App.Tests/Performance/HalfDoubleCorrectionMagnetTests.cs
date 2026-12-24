namespace Sholto.App.Tests.Performance;

/// <summary>BEAT SYNC and Magnalock with a half/double BPM correction on a deck. The correction renames the tempo; the beat
/// grid and the audio stay as they were.</summary>
public class HalfDoubleCorrectionMagnetTests
{
    // A held lock nudges the follower by up to 0.5 % to keep it in phase.
    private const double HoldNudge = 0.006;

    [Fact]
    public void Two_halved_decks_sync_and_hold_like_uncorrected_ones()
    {
        var s = new MagnetSim(128, 30.0, 126, 20.3);
        s.D1.Session.HalveBpm();
        s.D2.Session.HalveBpm();

        s.M.SyncTo(1);
        s.Run(5);

        Assert.True(s.M.IsLocked);
        Assert.Equal(1.0f, s.D1.Session.Tempo.PlaybackSpeed);
        Assert.Equal(128.0 / 126, s.D2.Session.Tempo.PlaybackSpeed, HoldNudge);
        Assert.Equal(0, s.ErrMs(), 5.0);
    }

    /// <summary>Correcting the number of a deck in a held lock changes nothing that is heard.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Halving_one_deck_of_a_held_lock_keeps_the_lock_and_both_speeds(int halved)
    {
        var s = new MagnetSim(128, 30.0, 126, 20.3);
        s.M.SyncTo(1);
        s.Run(1);
        Assert.True(s.M.IsLocked);
        int seeks = s.Seeks.Count;

        (halved == 1 ? s.D1 : s.D2).Session.HalveBpm();
        s.Run(5);

        Assert.True(s.M.IsLocked);
        Assert.Equal(1.0f, s.D1.Session.Tempo.PlaybackSpeed);
        Assert.Equal(128.0 / 126, s.D2.Session.Tempo.PlaybackSpeed, HoldNudge);
        Assert.Equal(seeks, s.Seeks.Count);
    }

    /// <summary>A 128 corrected to 64 and a real 64: the tempos match, but one grid has two beats for each beat of the
    /// other, so there is no bar phase to align.</summary>
    [Fact]
    public void Beat_sync_to_a_deck_with_another_correction_matches_the_tempo_only()
    {
        var s = new MagnetSim(128, 30.0, 66, 20.3);
        s.D1.Session.HalveBpm();

        s.M.SyncTo(1);
        s.Run(5);

        Assert.Equal(64, s.D2.Session.EffectiveBpm, 3);
        Assert.Equal(64.0 / 66, s.D2.Session.Tempo.PlaybackSpeed, 5);
        Assert.False(s.M.IsLocked);
        Assert.Empty(s.Seeks);
    }

    [Fact]
    public void Magnalock_never_snaps_two_decks_with_different_corrections_by_itself()
    {
        var s = new MagnetSim(128, 30.5, 64, 30.5);
        s.D1.Session.HalveBpm();

        s.Run(2);
        s.Jog(2, 0.003);
        s.Run(5);

        Assert.False(s.M.IsLocked);
        Assert.Empty(s.Links);
        Assert.Empty(s.Seeks);
    }
}
