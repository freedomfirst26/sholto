using Sholto.Data.Library;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The phrase-queued start: deck A (0) plays, deck B (1) is queued onto A's next phrase line. Both decks at
/// 124 BPM with phrase lines every 8 bars from bar 0 unless stated.</summary>
public class TransitionConductorTests
{
    // One frame at 124 BPM is 0.0083 bar; a position checked on a frame boundary is within that.
    private const double FrameBars = 0.01;

    private static TransitionSim Queued(double barA = 10, double barB = 32, double bpmB = 124)
    {
        var sim = new TransitionSim(bpmB: bpmB);
        sim.PlaceA(barA);
        sim.PlaceB(barB);
        sim.Queue();
        return sim;
    }

    private static double ExpectedB(TransitionSim sim) =>
        sim.Last.ToBar - (sim.Last.FromBar - sim.Bars.Bar(0));

    [Fact]
    public void Queue_arms_and_counts_bars()
    {
        var sim = Queued();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(TransitionStage.Armed, sim.Last.Stage);
        Assert.Equal(0, sim.Last.FromDeck);
        Assert.Equal(1, sim.Last.ToDeck);
        Assert.Equal(16, sim.Last.FromBar);
        Assert.Equal(32, sim.Last.ToBar);
        Assert.Equal(6, sim.Last.BarsToGo);
        Assert.Equal(8, sim.Last.LengthBars);
    }

    [Fact]
    public void Counts_beats_in_the_last_bar()
    {
        var sim = Queued();

        sim.RunUntilA(15.3);

        Assert.Equal(1, sim.Last.BarsToGo);
        Assert.Equal(3, sim.Last.BeatsToGo);
    }

    [Fact]
    public void Queue_and_cancel_are_logged_under_the_Transition_tag()
    {
        var sim = Queued();
        sim.Queue();

        var lines = sim.Logs.Lines;
        Assert.All(lines, l => Assert.Equal("Transition", l.Tag));
        Assert.Contains(lines, l => l.Message.StartsWith("queue requested"));
        Assert.Contains(lines, l => l.Message.StartsWith("plan:"));
        Assert.Contains(lines, l => l.Message == "cancelled");
    }

    [Fact]
    public void Second_press_cancels()
    {
        var sim = Queued();

        sim.Queue();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
    }

    [Fact]
    public void Refusal_shows_then_clears()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10, playing: false);
        sim.PlaceB(32);

        sim.Queue();

        Assert.Equal(TransitionStage.Refused, sim.Last.Stage);
        Assert.Equal(TransitionRefusal.OtherNotPlaying, sim.Last.Why);
        sim.Run(1.5);
        Assert.Equal(TransitionStage.Refused, sim.Conductor.Stage);
        sim.Run(0.6);
        Assert.Equal(TransitionStage.Idle, sim.Conductor.Stage);
        Assert.Equal(TransitionStage.Idle, sim.Last.Stage);
        Assert.Equal(-1, sim.Last.ToDeck);
    }

    [Fact]
    public void Queue_matches_the_incoming_tempo()
    {
        var sim = Queued(bpmB: 120);

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(124, sim.B.EffectiveBpm, 2);
    }

    [Fact]
    public void Pre_roll_starts_two_bars_early_and_silent()
    {
        var sim = Queued();

        sim.RunUntilA(13.95);
        Assert.False(sim.B.Loading.IsPlaying);
        sim.RunUntilA(14.0);

        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal(0, sim.B.AutomationGain);
        Assert.Equal(0f, sim.B.Mixer.Volume);
        Assert.InRange(sim.Bars.Bar(1), 30 - FrameBars, 30 + FrameBars);
        Assert.True(sim.Magnet.IsLocked);
    }

    [Fact]
    public void Incoming_comes_in_on_the_line()
    {
        var sim = Queued();

        sim.RunUntilA(16);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(TransitionStage.Running, sim.Last.Stage);
        Assert.True(sim.B.AutomationGain > 0);
        Assert.Equal((float)sim.B.AutomationGain, sim.B.Mixer.Volume);
        Assert.Equal(32, (int)Math.Floor(sim.Bars.Bar(1)));
        double offBars = (sim.Bars.Bar(1) - 32) - (sim.Bars.Bar(0) - 16);
        Assert.True(Math.Abs(offBars) * sim.B.SectionGrid.BarPeriodSec <= 0.005, $"off by {offBars} bars");
    }

    [Fact]
    public void Early_press_goes_to_the_line_after()
    {
        var sim = Queued(barA: 15.2);

        Assert.Equal(24, sim.Last.FromBar);
        sim.RunUntilA(21.95);
        Assert.False(sim.B.Loading.IsPlaying);
        sim.RunUntilA(22);
        Assert.True(sim.B.Loading.IsPlaying);
        sim.RunUntilA(24);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
    }

    [Fact]
    public void A_whole_bar_offset_is_corrected_before_the_line()
    {
        var sim = Queued();
        sim.RunUntilA(14.5);

        sim.Jump(1, 1);
        Assert.InRange(sim.Bars.Bar(1) - ExpectedB(sim), 1 - FrameBars, 1 + FrameBars);
        sim.RunUntilA(15);

        Assert.InRange(sim.Bars.Bar(1) - ExpectedB(sim), -FrameBars, FrameBars);
        sim.RunUntilA(16);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(32, (int)Math.Floor(sim.Bars.Bar(1)));
    }

    [Fact]
    public void An_outgoing_jump_forward_moves_the_exit_to_the_next_valid_line()
    {
        var sim = Queued(barA: 14);
        Assert.Equal(16, sim.Last.FromBar);

        sim.Jump(0, 4);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(24, sim.Last.FromBar);
        Assert.False(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void An_outgoing_jump_back_moves_the_exit_to_a_valid_line()
    {
        var sim = Queued(barA: 14);

        sim.Jump(0, -11);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(8, sim.Last.FromBar);
    }

    [Fact]
    public void An_outgoing_jump_in_pre_roll_puts_the_incoming_deck_back_and_plans_again()
    {
        var sim = Queued(barB: 33.5);
        double cue = sim.B.PlaybackSeconds;
        sim.RunUntilA(14.5);
        Assert.True(sim.B.Loading.IsPlaying);

        sim.Jump(0, -6);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(16, sim.Last.FromBar);
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Equal(cue, sim.B.PlaybackSeconds, 3);
        Assert.Equal(1, sim.B.AutomationGain);
    }

    [Fact]
    public void Raising_the_incoming_fader_in_pre_roll_keeps_it_silent()
    {
        var sim = Queued();
        sim.RunUntilA(14.5);

        sim.B.ChannelGain = 1;
        sim.Step();

        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);
        Assert.Equal(0f, sim.B.Mixer.Volume);
        Assert.Equal(1, sim.B.ChannelGain);
        sim.RunUntilA(16);
        Assert.True(sim.B.Mixer.Volume > 0);
    }

    [Fact]
    public void A_broken_lock_never_moves_the_outgoing_deck()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.B.SetTempoPosition(0.5);
        sim.Queue();
        sim.RunUntilA(14.3);
        Assert.True(sim.Magnet.IsLocked);
        sim.Seeks.Clear();
        var links = new List<MagnetLink>();
        sim.Magnet.LinkChanged += links.Add;

        sim.B.SetTempoPosition(0.6);
        sim.Step();

        Assert.Contains(MagnetLink.Eligible, links);   // the fader move broke the lock...
        Assert.True(sim.Magnet.IsLocked);              // ...and the conductor locked it again on the same frame
        sim.RunUntilA(16);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.DoesNotContain(sim.Seeks, s => s.Deck == 0);
        Assert.Equal(32, (int)Math.Floor(sim.Bars.Bar(1)));
    }

    [Fact]
    public void A_new_track_on_the_incoming_deck_cancels()
    {
        var sim = Queued();
        sim.Step();

        sim.LoadAnotherTrack(1);
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
    }

    [Fact]
    public void Outgoing_stopping_cancels_and_restores_the_cue()
    {
        var sim = Queued(barB: 33.5);
        double cue = sim.B.PlaybackSeconds;
        sim.RunUntilA(14.5);
        Assert.True(sim.B.Loading.IsPlaying);

        sim.PortsA.Spy.Pause();
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Equal(cue, sim.B.PlaybackSeconds, 3);
        Assert.Equal(1, sim.B.AutomationGain);
    }

    [Fact]
    public void Playing_the_incoming_deck_by_hand_cancels()
    {
        var sim = Queued();
        sim.Step();

        sim.B.TogglePlay();
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void A_jog_cancels()
    {
        var sim = Queued();
        sim.Step();

        sim.Jog(0);
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
    }

    [Fact]
    public void A_loop_cancels()
    {
        var sim = Queued();
        sim.RunUntilA(14.5);

        sim.Loop(0);
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
        Assert.False(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void Late_start_when_the_incoming_cue_is_too_early_in_the_track()
    {
        var sim = new TransitionSim();
        sim.SetGrid(1, 124, 1.0);
        sim.PlaceA(10);
        sim.PlaceB(0);
        sim.Queue();
        Assert.Equal(0, sim.Last.ToBar);

        sim.RunUntilA(14.5);
        Assert.False(sim.B.Loading.IsPlaying);
        sim.RunUntilA(16);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.True(sim.B.AutomationGain > 0);
        double offBars = sim.Bars.Bar(1) - (sim.Bars.Bar(0) - 16);
        Assert.True(Math.Abs(offBars) * sim.B.SectionGrid.BarPeriodSec <= 0.005, $"off by {offBars} bars");
    }

    [Fact]
    public void Starts_on_the_line_when_there_is_no_audio_before_the_entry()
    {
        var sim = new TransitionSim();
        sim.SetGrid(1, 124, 0);
        sim.PlaceA(10);
        sim.PlaceB(0);
        sim.Queue();

        sim.RunUntilA(15.99);
        Assert.False(sim.B.Loading.IsPlaying);
        sim.RunUntilA(16);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
        double offBars = sim.Bars.Bar(1) - (sim.Bars.Bar(0) - 16);
        Assert.True(Math.Abs(offBars) * sim.B.SectionGrid.BarPeriodSec <= 0.005, $"off by {offBars} bars");
    }

    [Fact]
    public void Publishes_only_on_change()
    {
        var sim = Queued();
        int before = sim.Events.Count;

        sim.Run(0.1);

        // 0.1 s is under a beat: the bar count and the blink cannot both move on every frame.
        Assert.InRange(sim.Events.Count - before, 0, 2);
    }

    [Fact]
    public void The_blink_follows_the_beat_while_armed()
    {
        var sim = Queued();

        sim.Run(2);

        var flashes = sim.Events.Where(e => e.Stage == TransitionStage.Armed).Select(e => e.FlashOn).ToList();
        Assert.Contains(true, flashes);
        Assert.Contains(false, flashes);
    }

    [Fact]
    public void A_press_just_before_a_line_plans_once_not_on_every_frame()
    {
        var sim = Queued(barA: 15.2);   // line 16 is under 4 beats away, so the plan is line 24, more than a phrase ahead

        sim.RunUntilA(24);

        Assert.Equal(1, sim.Logs.Lines.Count(l => l.Message.StartsWith("plan:")));
        Assert.DoesNotContain(sim.Logs.Lines, l => l.Message.Contains("planning again"));
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
    }

    [Fact]
    public void A_press_in_a_long_lead_in_before_the_first_bar_plans_once()
    {
        var sim = new TransitionSim(phaseBarA: 7);
        sim.SetGrid(0, 124, 8.0);
        sim.PlaceA(-3);   // the first phrase line is bar 7, ten bars ahead
        sim.PlaceB(32);
        sim.Queue();
        Assert.Equal(7, sim.Last.FromBar);

        sim.RunUntilA(1);

        Assert.Equal(1, sim.Logs.Lines.Count(l => l.Message.StartsWith("plan:")));
        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
    }

    [Fact]
    public void After_a_late_press_a_jump_back_still_moves_the_exit_to_the_nearer_line()
    {
        var sim = Queued(barA: 15.2);
        Assert.Equal(24, sim.Last.FromBar);

        sim.Jump(0, -2);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(16, sim.Last.FromBar);
    }
}
