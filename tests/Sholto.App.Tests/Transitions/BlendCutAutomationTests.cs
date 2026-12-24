using Sholto.App.Dsp;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>What the decks do through a blend and a cut: deck A (0) plays and leaves, deck B (1) comes in on A's bar 16.
/// Both at 124 BPM, faders unmeasured (so at unity) unless a test moves them.</summary>
public class BlendCutAutomationTests
{
    private const int Low = 0;
    private const int Vocals = 1;

    private static TransitionSim Queued(TransitionShape shape = TransitionShape.Blend)
    {
        var sim = new TransitionSim();
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Settings.Change(sim.Settings.Current with { Shape = shape });
        sim.Queue();
        return sim;
    }

    private static (float Out, float In) Step(int bar)
    {
        new EqualPowerCrossfade().ComputeGains((bar + 1) / 9.0, out float gainOut, out float gainIn);
        return (gainOut, gainIn);
    }

    [Fact]
    public void Blend_steps_out_and_in_each_bar()
    {
        var sim = Queued();

        for (int bar = 0; bar < 8; bar++)
        {
            sim.RunUntilA(16.5 + bar);

            var (gainOut, gainIn) = Step(bar);
            Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
            Assert.Equal(gainOut, sim.A.AutomationGain, 5);
            Assert.Equal(gainIn, sim.B.AutomationGain, 5);
        }
    }

    [Fact]
    public void Faders_stay_the_ceiling()
    {
        var sim = Queued();
        sim.A.ChannelGain = 0.8;
        sim.B.ChannelGain = 0.5;

        sim.RunUntilA(18.5);

        Assert.Equal(0.8 * Step(2).Out, sim.A.Mixer.Volume, 4);
        Assert.Equal(0.5 * Step(2).In, sim.B.Mixer.Volume, 4);
        Assert.Equal(0.5, sim.B.ChannelGain!.Value, 4);
    }

    [Fact]
    public void In_low_is_off_until_the_end_line()
    {
        var sim = Queued();

        sim.RunUntilA(14.5);
        Assert.Equal(0, sim.EqCaps(1)[Low]);
        sim.RunUntilA(23.9);
        Assert.Equal(0, sim.EqCaps(1)[Low]);
        sim.RunUntilA(24);

        Assert.Equal([1, 1, 1], sim.EqCaps(1));
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
    }

    [Theory]
    [InlineData(14.5)]
    [InlineData(18.5)]
    public void Touching_in_low_releases_it(double atBar)
    {
        var sim = Queued();
        sim.RunUntilA(atBar);

        sim.B.Effects.SetEq(Low, 0.3);
        sim.Step();
        Assert.Equal(1, sim.EqCaps(1)[Low]);

        sim.B.Effects.SetEq(Low, 0.5);   // back where it was: it stays the DJ's
        sim.RunUntilA(20);
        Assert.Equal(1, sim.EqCaps(1)[Low]);
    }

    [Fact]
    public void Touching_a_capped_stem_releases_it()
    {
        var sim = Queued();
        sim.Settings.Change(sim.Settings.Current with { In = sim.Settings.Current.In with { Vocals = false } });
        sim.RunUntilA(17);
        Assert.Equal(0, sim.StemCaps(1)[Vocals]);

        sim.B.VocalsActive = !sim.B.VocalsActive;
        sim.Step();

        Assert.Equal(1, sim.StemCaps(1)[Vocals]);
    }

    [Fact]
    public void Raising_the_incoming_fader_before_the_line_keeps_the_blend()
    {
        var sim = Queued();
        sim.B.ChannelGain = 0;
        sim.RunUntilA(14.5);
        sim.B.ChannelGain = 1;

        sim.RunUntilA(18.5);

        Assert.Equal(Step(2).In, sim.B.AutomationGain, 5);
    }

    [Fact]
    public void A_crossfader_move_while_running_releases_the_gains_it_moved()
    {
        var sim = Queued();
        sim.RunUntilA(17.5);

        sim.A.SetCrossfadeGain(0.5f);   // the crossfader only turned deck A down
        sim.Step();
        Assert.InRange(sim.A.AutomationGain, Step(1).Out, 1);
        sim.RunUntilA(17.8);            // over a beat later

        Assert.Equal(1, sim.A.AutomationGain);
        Assert.Equal(Step(1).In, sim.B.AutomationGain, 5);
    }

    [Fact]
    public void Outgoing_pauses_at_the_end()
    {
        var sim = Queued();

        sim.RunUntilA(24);

        Assert.Equal(TransitionStage.Done, sim.Last.Stage);
        Assert.False(sim.A.Loading.IsPlaying);
        Assert.True(sim.A.IsLoaded);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal(1, sim.A.AutomationGain);
        Assert.Equal(1, sim.B.AutomationGain);
    }

    [Fact]
    public void Outgoing_keeps_playing_when_the_dj_took_its_fader()
    {
        var sim = Queued();
        sim.A.ChannelGain = 1;
        sim.RunUntilA(20);

        sim.A.ChannelGain = 0.7;
        sim.RunUntilA(24.5);

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.Equal(1, sim.A.AutomationGain);
    }

    [Fact]
    public void Cut_swaps_on_the_line_and_pauses_the_outgoing_deck()
    {
        var sim = Queued(TransitionShape.Cut);
        Assert.Equal(0, sim.Last.LengthBars);

        sim.RunUntilA(15.95);
        Assert.Equal(1, sim.A.AutomationGain);
        Assert.Equal(0, sim.B.AutomationGain);
        sim.RunUntilA(16.5);

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.False(sim.A.Loading.IsPlaying);
        Assert.InRange(sim.Bars.Bar(0), 15.99, 16.01);
        Assert.Equal(1f, sim.B.Mixer.Volume);
    }

    [Fact]
    public void Cut_ignores_the_columns()
    {
        var sim = Queued(TransitionShape.Cut);

        sim.RunUntilA(15);

        Assert.Equal(0, sim.Settings.Current.In.Low);
        Assert.Equal([1, 1, 1], sim.EqCaps(1));
        Assert.Equal([1, 1, 1], sim.StemCaps(1));
    }

    [Fact]
    public void Changing_to_cut_in_the_pre_roll_lets_the_caps_go()
    {
        var sim = Queued();
        sim.RunUntilA(14.5);
        Assert.Equal(0, sim.EqCaps(1)[Low]);

        sim.Settings.Change(sim.Settings.Current with { Shape = TransitionShape.Cut });
        sim.Step();

        Assert.Equal(1, sim.EqCaps(1)[Low]);
    }

    [Fact]
    public void An_out_stem_off_caps_that_group_from_the_line()
    {
        var sim = Queued();
        sim.Settings.Change(sim.Settings.Current with { Out = sim.Settings.Current.Out with { Vocals = false } });

        sim.RunUntilA(15.95);
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        sim.RunUntilA(16.1);

        Assert.Equal([1, 0, 1], sim.StemCaps(0));
    }

    [Fact]
    public void Abort_releases_every_cap()
    {
        var sim = Queued();
        sim.RunUntilA(14.5);

        sim.Queue();   // again: cancel

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        AssertNeutral(sim);
    }

    [Fact]
    public void Settings_lock_on_the_line_and_reset_after_done()
    {
        var sim = Queued();
        sim.Settings.Change(sim.Settings.Current with { In = sim.Settings.Current.In with { Low = 0.4 } });
        sim.RunUntilA(15.9);
        Assert.True(sim.Settings.Editable);
        sim.RunUntilA(16.1);
        Assert.False(sim.Settings.Editable);
        Assert.Equal(0.4, sim.Settings.Current.In.Low);

        sim.RunUntilA(24);

        Assert.True(sim.Settings.Editable);
        Assert.Equal(0, sim.Settings.Current.In.Low);
        Assert.True(sim.SettingsEvents.Received[^1].Editable);
    }

    [Fact]
    public void A_jump_that_plans_again_keeps_the_settings()
    {
        var sim = Queued(TransitionShape.Cut);
        sim.RunUntilA(14.5);

        sim.Jump(0, -6);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(TransitionShape.Cut, sim.Settings.Current.Shape);
    }

    [Fact]
    public void A_loop_while_mixing_cancels_and_both_decks_play_on()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.Loop(0);
        sim.Step();

        AssertLetGo(sim);
    }

    [Fact]
    public void A_jump_of_the_outgoing_deck_while_mixing_cancels_and_both_decks_play_on()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.Jump(0, 4);
        sim.Step();

        AssertLetGo(sim);
    }

    [Fact]
    public void Stopping_the_incoming_deck_while_mixing_gives_the_outgoing_deck_back()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.B.TogglePlay();
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        AssertNeutral(sim);
    }

    [Fact]
    public void Stopping_the_outgoing_deck_while_mixing_ends_the_blend_there()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.A.TogglePlay();
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.False(sim.A.Loading.IsPlaying);
        Assert.True(sim.B.Loading.IsPlaying);
        AssertNeutral(sim);
    }

    [Fact]
    public void A_deck_spinning_down_keeps_its_blend_level_until_it_has_stopped()
    {
        var sim = Queued();
        sim.RunUntilA(18.5);

        sim.A.IsScratching = sim.A.IsBraking = true;   // PLAY pressed on deck A: the turntable brake
        sim.Step();
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(Step(2).Out, sim.A.AutomationGain, 5);
        sim.A.TogglePlay();
        sim.A.IsScratching = sim.A.IsBraking = false;
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void A_scratch_while_mixing_cancels_and_both_decks_play_on()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.B.IsScratching = true;
        sim.Step();

        AssertLetGo(sim);
    }

    [Fact]
    public void A_jog_nudge_while_mixing_keeps_the_blend()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        sim.Jog(1);
        sim.RunUntilA(19.5);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(Step(3).In, sim.B.AutomationGain, 5);
    }

    private static void AssertLetGo(TransitionSim sim)
    {
        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.True(sim.Settings.Editable);
        AssertNeutral(sim);
    }

    private static void AssertNeutral(TransitionSim sim)
    {
        for (int deck = 0; deck < 2; deck++)
        {
            Assert.Equal(1, sim.Decks.DeckFor(deck).AutomationGain);
            Assert.Equal([1, 1, 1], sim.EqCaps(deck));
            Assert.Equal([1, 1, 1], sim.StemCaps(deck));
        }
    }
}
