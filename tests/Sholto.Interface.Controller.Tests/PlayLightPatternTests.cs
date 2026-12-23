using Microsoft.Extensions.Options;
using Sholto.Interface.Controller.PlayLights;

namespace Sholto.Interface.Controller.Tests;

public class PlayLightPatternTests
{
    private readonly PlayLightPattern _pattern = new(Options.Create(new PlayLightChaseOptions()));
    private readonly PlayLightHandover _handover = new(Options.Create(new PlayLightChaseOptions()));

    [Theory]
    [InlineData(0.0, true, false, false)]
    [InlineData(1.5, false, true, false)]
    [InlineData(2.9, false, false, true)]
    [InlineData(3.0, false, false, false)]
    [InlineData(4.0, true, false, false)]
    [InlineData(-1.0, false, false, false)]   // the beat before the first downbeat is a beat 4
    [InlineData(-4.0, true, false, false)]
    public void Beats_one_to_three_light_one_each_and_four_is_dark(double beat, bool inLit, bool outLit, bool sync) =>
        Assert.Equal(new ChaseLights(inLit, outLit, sync, false), _pattern.At(beat, 4, -1));

    [Theory]
    [InlineData(48.25, true)]    // 4 bars before bar 16: once per beat
    [InlineData(48.75, false)]
    [InlineData(60.1, true)]     // last bar: twice per beat
    [InlineData(60.3, false)]
    [InlineData(60.6, true)]
    [InlineData(60.8, false)]
    public void The_countdown_flashes_all_three(double beat, bool on) =>
        Assert.Equal(new ChaseLights(on, on, on, true), _pattern.At(beat, 4, 16));

    [Theory]
    [InlineData(47.0)]   // more than 4 bars out
    [InlineData(64.0)]   // on the boundary
    public void No_countdown_outside_the_last_bars(double beat) =>
        Assert.False(_pattern.At(beat, 4, 16).Countdown);

    [Fact]
    public void A_deck_being_cued_and_never_heard_chases()
    {
        _handover.SetPlaying(0, true);
        _handover.SetGain(1, true, 0);
        _handover.SetPlaying(1, true);
        Assert.True(_handover.Runs(0));
        Assert.True(_handover.Runs(1));
    }

    [Fact]
    public void A_heard_deck_faded_out_under_the_other_stops_and_starts_again_when_faded_in()
    {
        _handover.SetPlaying(0, true);
        _handover.SetPlaying(1, true);
        _handover.SetGain(0, true, 0.01);
        Assert.False(_handover.Runs(0));
        Assert.True(_handover.Runs(1));
        _handover.SetGain(0, true, 0.8);
        Assert.True(_handover.Runs(0));
    }

    [Fact]
    public void A_faded_out_deck_keeps_chasing_when_the_other_is_not_heard()
    {
        _handover.SetPlaying(0, true);
        _handover.SetGain(0, true, 0);
        Assert.True(_handover.Runs(0));
        _handover.SetGain(1, true, 0);
        _handover.SetPlaying(1, true);
        Assert.True(_handover.Runs(0));
    }

    [Fact]
    public void Stopping_forgets_the_deck_was_heard()
    {
        _handover.SetPlaying(1, true);
        _handover.SetPlaying(0, true);
        _handover.SetPlaying(0, false);
        _handover.SetGain(0, true, 0);
        _handover.SetPlaying(0, true);
        Assert.True(_handover.Runs(0));
    }

    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new PlayLightChaseOptions();
        Assert.True(options.Enabled);
        Assert.Equal(4, options.CountdownBars);
        Assert.False(options.SyncStaysLit);
        Assert.Equal(0.05, options.AudibleGain);
    }
}
