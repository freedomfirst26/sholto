using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Performance;

/// <summary>Magnalock switched off and on at the chain: off, the magnet does nothing by itself; BEAT SYNC still locks.</summary>
public class MagnalockSwitchTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "magnalock");

    private static void Toggle(MagnetSim s) => s.Magnalock.Handle(new ToggleMagnalock(Origin));

    // Deck 2 is jogged to 100 ms off the bar: inside the jog-release window, outside the 40 ms centre zone.
    private static MagnetSim JoggedNearTheBeat(bool on)
    {
        var s = new MagnetSim(128, 30.0, 128, 30.080);
        if (!on) Toggle(s);
        s.Step();
        for (int i = 0; i < 5; i++) { s.Jog(2, 0.004); s.Step(); }
        return s;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_jog_release_near_the_beat_snaps_only_with_it_on(bool on)
    {
        var s = JoggedNearTheBeat(on);
        double err = s.ErrMs();
        s.Run(3);

        Assert.Equal(on, s.M.IsLocked);
        Assert.Equal(on, s.Seeks.Count > 0);
        if (!on) Assert.Equal(err, s.ErrMs(), 1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_centre_zone_snaps_only_with_it_on(bool on)
    {
        var s = new MagnetSim(128, 30.0, 128, 30.020);
        if (!on) Toggle(s);
        s.Run(3);

        Assert.Equal(on, s.M.IsLocked);
        Assert.Equal(on, s.Seeks.Count > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_wheel_holds_and_the_beats_glow_only_with_it_on(bool on)
    {
        var s = JoggedNearTheBeat(on);

        Assert.Equal(on, s.M.Factor() > 0);
        Assert.Equal(on, s.D1.Session.MagneticGlowSec >= 0);
        Assert.Equal(on, s.D2.Session.MagneticGlowSec >= 0);
    }

    [Fact]
    public void Switching_off_clears_the_glow_at_once()
    {
        var s = JoggedNearTheBeat(on: true);
        Toggle(s);

        Assert.Equal(-1, s.D1.Session.MagneticGlowSec);
        Assert.Equal(-1, s.D2.Session.MagneticGlowSec);
    }

    [Fact]
    public void Switching_off_while_locked_lets_go_at_once_and_moves_nothing()
    {
        var s = new MagnetSim(128, 30.0, 126, 20.3);
        s.M.SyncTo(1);
        s.Run(1);
        Assert.True(s.M.IsLocked);
        int seeks = s.Seeks.Count;
        double bpm1 = s.D1.Session.EffectiveBpm, bpm2 = s.D2.Session.EffectiveBpm;

        Toggle(s);

        Assert.False(s.M.IsLocked);
        Assert.EndsWith("Off", s.Links[^1]);
        s.Run(3);
        Assert.False(s.M.IsLocked);
        Assert.Equal(seeks, s.Seeks.Count);
        Assert.Equal(bpm1, s.D1.Session.EffectiveBpm);
        Assert.Equal(bpm2, s.D2.Session.EffectiveBpm);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Beat_sync_locks_with_it_off_until_the_jog_or_the_fader_is_touched_and_never_re_locks(bool jog)
    {
        var s = new MagnetSim(128, 30.0, 126, 20.3);
        Toggle(s);
        s.D2.Session.SetTempoPosition(0.5);
        s.Step();

        s.M.SyncTo(1);
        s.Run(5);
        Assert.True(s.M.IsLocked);
        Assert.True(Math.Abs(s.ErrMs()) < 5);
        Assert.Equal(128, s.D2.Session.EffectiveBpm, 1);
        Assert.Equal(0, s.M.Factor());

        if (jog) s.Jog(2, 0.003);
        else s.D2.Session.SetTempoPosition(0.5 + 5 / 127.0);
        s.Step();
        Assert.False(s.M.IsLocked);
        int seeks = s.Seeks.Count;

        s.Run(5);
        Assert.False(s.M.IsLocked);
        Assert.Equal(seeks, s.Seeks.Count);
        Assert.DoesNotContain(s.Links, l => l.EndsWith("Eligible"));
    }

    [Fact]
    public void Switching_on_waits_for_a_new_jog()
    {
        var s = new MagnetSim(128, 30.0, 128, 30.000);
        Toggle(s);
        s.Step();
        for (int i = 0; i < 5; i++) { s.Jog(2, 0.004); s.Step(); }

        Toggle(s);
        s.Run(5);
        Assert.False(s.M.IsLocked);
        Assert.Empty(s.Seeks);

        s.Jog(2, 0.001);
        s.Run(1);
        Assert.True(s.M.IsLocked);
    }

    [Fact]
    public void The_switch_starts_on_and_publishes_each_change()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var events = new RecordingHandler<MagnalockChanged>();
        var chosen = new List<bool>();
        var magnalock = new MagnalockSwitch(bus, Options.Create(new MagnetismOptions()));
        magnalock.Chosen += chosen.Add;
        magnalock.Start();
        bus.Subscribe(events);

        magnalock.Handle(new ToggleMagnalock(Origin));
        magnalock.Restore(true);
        magnalock.Restore(true);

        Assert.Equal([true, false, true], events.Received.Select(e => e.On));
        Assert.Equal([false], chosen);
    }
}
