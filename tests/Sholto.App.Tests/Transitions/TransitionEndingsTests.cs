using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The mix is the DJ's: what a transition leaves alone, and how it ends. Deck A (0) plays, deck B (1) starts on A's
/// bar 16; no sections are known, so OUT is 8 bars later, at bar 24.</summary>
public class TransitionEndingsTests
{
    private const int Vocals = 1;

    private static TransitionSim Queued(TransitionStemMove move = TransitionStemMove.Switch)
    {
        var sim = new TransitionSim();
        sim.GiveStems(0);
        sim.GiveStems(1);
        sim.PlaceA(10);
        sim.PlaceB(32);
        var noVocals = new TransitionDeckSettings(Drums: true, Vocals: false, Instrumental: true);
        sim.Settings.Change(new TransitionSettings(TransitionLength.Auto, move, Out: noVocals, In: noVocals));
        sim.Queue();
        return sim;
    }

    [Theory]
    [InlineData(TransitionStemMove.Switch)]
    [InlineData(TransitionStemMove.Ride)]
    public void Volume_crossfader_EQ_and_filter_are_never_touched(TransitionStemMove move)
    {
        var sim = Queued(move);
        sim.A.ChannelGain = 0.8;
        sim.A.SetCrossfadeGain(0.5f);
        sim.B.ChannelGain = 0.6;
        int writesA = sim.EqAndFilterWrites(0), writesB = sim.EqAndFilterWrites(1);

        while (sim.Bars.Bar(0) < 26)
        {
            sim.Step();
            Assert.Equal(0.4f, sim.A.Mixer.Volume, 5);
            if (sim.Bars.Bar(0) > 16.1) Assert.Equal(0.6f, sim.B.Mixer.Volume, 5);
        }

        Assert.Equal(0.8, sim.A.ChannelGain!.Value, 5);
        Assert.Equal(0.6, sim.B.ChannelGain!.Value, 5);
        Assert.Equal((writesA, writesB), (sim.EqAndFilterWrites(0), sim.EqAndFilterWrites(1)));
    }

    [Fact]
    public void The_DJs_fader_moves_play_as_they_are_and_change_nothing_else()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.A.ChannelGain = 0.3;
        sim.B.SetCrossfadeGain(0.7f);
        sim.RunUntilA(20);

        Assert.Equal(0.3f, sim.A.Mixer.Volume, 5);
        Assert.Equal(0.7f, sim.B.Mixer.Volume, 5);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal([true, false, true], sim.StemsOn(0));
    }

    [Fact]
    public void At_OUT_both_decks_play_on()
    {
        var sim = Queued();

        sim.RunUntilA(26);

        Assert.Equal(TransitionStage.Done, sim.Last.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.InRange(sim.Bars.Bar(0), 26, 26.1);
    }

    [Fact]
    public void Settings_lock_on_the_line_and_reset_after_OUT()
    {
        var sim = Queued();
        sim.RunUntilA(15.9);
        Assert.True(sim.Settings.Editable);
        sim.RunUntilA(16.1);
        Assert.False(sim.Settings.Editable);
        Assert.False(sim.Settings.Current.In.Vocals);

        sim.RunUntilA(24);

        Assert.True(sim.Settings.Editable);
        Assert.True(sim.Settings.Current.In.Vocals);
        Assert.True(sim.SettingsEvents.Received[^1].Editable);
    }

    [Fact]
    public void A_jump_that_plans_again_keeps_the_settings()
    {
        var sim = Queued(TransitionStemMove.Ride);
        sim.RunUntilA(14.5);

        sim.Jump(0, -6);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(TransitionStemMove.Ride, sim.Settings.Current.StemMove);
    }

    [Theory]
    [InlineData("loop")]
    [InlineData("jump")]
    [InlineData("scratch")]
    public void Taking_over_while_mixing_cancels_and_both_decks_play_on(string how)
    {
        var sim = Queued();
        sim.RunUntilA(18);

        switch (how)
        {
            case "loop": sim.Loop(0); break;
            case "jump": sim.Jump(0, 4); break;
            default: sim.B.IsScratching = true; break;
        }
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.True(sim.Settings.Editable);
        AssertNoCaps(sim);
    }

    [Fact]
    public void Stopping_the_incoming_deck_cancels_and_gives_the_outgoing_track_back_whole()
    {
        var sim = Queued();
        sim.RunUntilA(18);
        Assert.Equal([true, false, true], sim.StemsOn(0));

        sim.B.TogglePlay();
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.Equal([true, true, true], sim.StemsOn(0));
        AssertNoCaps(sim);
    }

    [Fact]
    public void Stopping_the_outgoing_deck_finishes_early_with_every_stem_back()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.A.TogglePlay();
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.False(sim.A.Loading.IsPlaying);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal([true, true, true], sim.StemsOn(0));
        Assert.Equal([true, true, true], sim.StemsOn(1));
        AssertNoCaps(sim);
    }

    [Fact]
    public void A_deck_spinning_down_is_still_mixing_until_it_has_stopped()
    {
        var sim = Queued();
        sim.RunUntilA(18.5);

        sim.A.IsScratching = sim.A.IsBraking = true;   // PLAY pressed on deck A: the turntable brake
        sim.Step();
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        sim.A.TogglePlay();
        sim.A.IsScratching = sim.A.IsBraking = false;
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void A_jog_nudge_while_mixing_keeps_the_transition()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.Jog(1);
        sim.RunUntilA(19.5);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
    }

    [Fact]
    public void Without_stems_the_start_the_count_and_the_end_are_the_same_and_no_stem_moves()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Settings.Change(sim.Settings.Current with { Out = default, In = default });
        sim.Queue();

        sim.RunUntilA(17);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal([true, true, true], sim.StemsOn(0));
        Assert.Equal([true, true, true], sim.StemsOn(1));
        AssertNoCaps(sim);
        sim.RunUntilA(24);

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
    }

    [Fact]
    public void Stems_that_land_half_way_join_in()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Settings.Change(sim.Settings.Current with { Out = sim.Settings.Current.Out with { Vocals = false } });
        sim.Queue();
        sim.RunUntilA(18);

        sim.GiveStems(0);
        sim.Step();

        Assert.False(sim.StemsOn(0)[Vocals]);
    }

    private static void AssertNoCaps(TransitionSim sim)
    {
        for (int deck = 0; deck < 2; deck++) Assert.Equal([1, 1, 1], sim.StemCaps(deck));
    }
}
