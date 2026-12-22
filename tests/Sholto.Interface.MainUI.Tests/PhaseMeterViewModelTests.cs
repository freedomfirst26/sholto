using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.Interface.MainUI.Tests;

public class PhaseMeterViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());

    private PhaseMeterViewModel Vm() => new(_bus, Options.Create(new PhaseMeterDisplayOptions()));

    private static PhaseMeterFrame Frame(bool bothPlaying, bool locked) =>
        new(1, 4, 1, 4, true, 0, 0, 2, locked, bothPlaying);

    /// <summary>Deck 1 on <paramref name="beat1"/>, deck 2 <paramref name="offsetBeats"/> behind it (rounded to a beat number).</summary>
    private static PhaseMeterFrame Playing(int beat1, double offsetBeats, bool bothPlaying = true)
    {
        int beat2 = ((beat1 - 1 - (int)Math.Round(offsetBeats)) % 4 + 4) % 4 + 1;
        return new(beat1, 4, beat2, 4, true, offsetBeats, offsetBeats * 468.75, 2, false, bothPlaying);
    }

    private void PlayBeats(int count, double offsetBeats, bool bothPlaying = true)
    {
        for (int i = 0; i < count; i++) _bus.Publish(Playing(i % 4 + 1, offsetBeats, bothPlaying));
    }

    [Fact]
    public void The_strip_is_empty_until_both_decks_play()
    {
        var vm = Vm();
        _bus.Publish(Frame(false, false));
        Assert.False(vm.ShowMeter);
        _bus.Publish(Frame(true, false));
        Assert.True(vm.ShowMeter);
    }

    [Fact]
    public void A_held_lock_keeps_the_strip_shown()
    {
        var vm = Vm();
        _bus.Publish(Frame(false, true));
        Assert.True(vm.ShowMeter);
    }

    [Fact]
    public void Decks_on_the_same_beat_hide_the_counters()
    {
        var vm = Vm();
        PlayBeats(8, 0.02);
        Assert.False(vm.BarsOff);
        Assert.Equal(string.Empty, vm.BarsOffTooltip);
    }

    [Fact]
    public void Decks_on_different_beats_show_the_counters_after_a_full_beat()
    {
        var vm = Vm();
        _bus.Publish(Playing(1, 1.0));
        Assert.False(vm.BarsOff);      // just seen: not yet a full beat
        _bus.Publish(Playing(2, 1.0));
        Assert.True(vm.BarsOff);
        Assert.Equal("Bars not lined up: deck 1 on beat 2, deck 2 on beat 1", vm.BarsOffTooltip);
        _bus.Publish(Playing(3, 1.0));
        Assert.Equal("Bars not lined up: deck 1 on beat 3, deck 2 on beat 2", vm.BarsOffTooltip);
    }

    [Fact]
    public void A_deck_stopping_hides_the_counters_at_once()
    {
        var vm = Vm();
        PlayBeats(4, 1.0);
        Assert.True(vm.BarsOff);
        _bus.Publish(Playing(1, 1.0, bothPlaying: false));
        Assert.False(vm.BarsOff);
        PlayBeats(4, 1.0, bothPlaying: false);
        Assert.False(vm.BarsOff);
    }

    [Fact]
    public void A_deck_without_a_grid_hides_the_counters()
    {
        var vm = Vm();
        PlayBeats(4, 2.0);
        Assert.True(vm.BarsOff);
        _bus.Publish(new PhaseMeterFrame(1, 4, 0, 4, false, 0, 0, 2, false, true));
        Assert.False(vm.BarsOff);
    }

    [Fact]
    public void A_flicker_at_the_beat_edge_does_not_blink_the_counters()
    {
        var vm = Vm();
        PlayBeats(4, 0.03);
        // A reading past half a beat that is gone before a full beat has passed.
        _bus.Publish(Playing(1, 0.6));
        _bus.Publish(Playing(1, 0.04));
        PlayBeats(4, 0.03);
        Assert.False(vm.BarsOff);

        // Shown, a short dip back into line does not hide them either.
        PlayBeats(4, 1.0);
        Assert.True(vm.BarsOff);
        _bus.Publish(new PhaseMeterFrame(1, 4, 1, 4, true, 0.45, 210, 2, false, true));
        Assert.True(vm.BarsOff);
        _bus.Publish(Playing(1, 1.0));
        Assert.True(vm.BarsOff);
    }

    [Fact]
    public void Lining_the_bars_up_hides_the_counters_after_a_full_beat()
    {
        var vm = Vm();
        PlayBeats(4, 1.0);
        Assert.True(vm.BarsOff);
        // Jogged into line part way through deck 1's beat 4: that part beat does not count.
        _bus.Publish(new PhaseMeterFrame(4, 4, 4, 4, true, 0.01, 5, 2, false, true));
        _bus.Publish(Playing(1, 0.0));
        Assert.True(vm.BarsOff);
        _bus.Publish(Playing(2, 0.0));
        Assert.False(vm.BarsOff);
    }

    [Fact]
    public void The_options_default_to_a_one_beat_hold_at_half_a_beat()
    {
        var o = new PhaseMeterDisplayOptions();
        Assert.Equal(1, o.BarsOffHoldBeats);
        Assert.Equal(0.5, o.BarsOffBeats);
    }
}
