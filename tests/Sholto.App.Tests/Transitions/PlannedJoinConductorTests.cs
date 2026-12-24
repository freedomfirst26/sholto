using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The DJ queues a deck a followed set planned a join into: deck A (0) leaves at bar 96, deck B (1) enters at its bar 16,
/// over 16 bars, and the outgoing vocals leave. Both decks at 124 BPM unless stated.</summary>
public class PlannedJoinConductorTests
{
    // One frame at 124 BPM is 0.0083 bar; a position checked on a frame boundary is within that.
    private const double FrameBars = 0.01;

    private static readonly TransitionDeckSettings Every = new(Drums: true, Vocals: true, Instrumental: true);
    private static readonly TransitionSettings Planned =
        new(TransitionLength.Sixteen, TransitionStemMove.Switch, Out: Every with { Vocals = false }, In: Every);

    private static readonly PlannedJoin Join = new(ToDeck: 1, FromBar: 96, ToBar: 16, Planned);

    private static TransitionSim Offered(double barA = 90, double bpmB = 124, PlannedJoin? join = null)
    {
        var sim = new TransitionSim(bpmB: bpmB, trackBars: 184);
        sim.GiveStems(0);
        sim.GiveStems(1);
        sim.PlaceA(barA);
        sim.PlaceB(4);
        sim.PlannedJoins.Offer(join ?? Join);
        return sim;
    }

    private static TransitionSim Queued(double barA = 90, double bpmB = 124, PlannedJoin? join = null)
    {
        var sim = Offered(barA, bpmB, join);
        sim.Queue();
        return sim;
    }

    [Fact]
    public void An_offered_join_does_nothing_until_the_DJ_queues()
    {
        var sim = Offered();

        sim.RunUntilA(120);

        Assert.Equal(TransitionStage.Idle, sim.Conductor.Stage);
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Empty(sim.Seeks);
    }

    [Fact]
    public void Starts_on_the_planned_bars_moves_the_planned_stems_and_ends_at_OUT()
    {
        var sim = Queued();
        Assert.Equal((TransitionStage.Armed, 96, 16, 16, 6), (sim.Last.Stage, sim.Last.FromBar, sim.Last.ToBar, sim.Last.LengthBars, sim.Last.BarsToGo));

        sim.RunUntilA(95.98);
        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);
        Assert.True(sim.B.HeldForStart);
        sim.RunUntilA(96);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.False(sim.B.HeldForStart);
        Assert.InRange(sim.Bars.Bar(1), 16 - FrameBars, 16 + 2 * FrameBars);
        Assert.Equal([true, false, true], sim.StemsOn(0));
        sim.RunUntilA(111.98);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        sim.RunUntilA(112.02);
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.True(sim.A.Loading.IsPlaying);   // the DJ stops it
    }

    [Fact]
    public void Volume_EQ_and_filter_are_never_touched()
    {
        var sim = Queued();
        sim.A.ChannelGain = 0.8;
        sim.B.ChannelGain = 0.6;
        int writes = sim.EqAndFilterWrites(0) + sim.EqAndFilterWrites(1);

        sim.RunUntilA(114);

        Assert.Equal(0.8, sim.A.ChannelGain!.Value, 5);
        Assert.Equal(0.6, sim.B.ChannelGain!.Value, 5);
        Assert.Equal(writes, sim.EqAndFilterWrites(0) + sim.EqAndFilterWrites(1));
    }

    [Fact]
    public void A_deck_without_an_offer_goes_by_the_phrase_lines()
    {
        var sim = Queued(join: Join with { ToDeck = 0 });

        Assert.Equal((96, 0), (sim.Last.FromBar, sim.Last.ToBar));   // deck B's cue is bar 4
        Assert.Equal(TransitionLength.Auto, sim.Settings.Current.Length);
    }

    [Fact]
    public void A_far_planned_bar_waits_and_follows_a_tempo_the_DJ_changes_meanwhile()
    {
        var sim = Queued(barA: 10);
        Assert.Equal(86, sim.Last.BarsToGo);

        sim.RunUntilA(20);
        sim.A.SetEffectiveBpm(128);
        sim.RunUntilA(60);

        Assert.Equal((TransitionStage.Armed, 96), (sim.Conductor.Stage, sim.Last.FromBar));
        Assert.Equal(128, sim.B.EffectiveBpm, 1);
        sim.RunUntilA(96);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(-40)]
    public void A_jump_back_while_queued_keeps_the_planned_bar(double bars)
    {
        var sim = Queued();
        sim.Step();

        sim.Jump(0, bars);
        sim.RunUntilA(90);

        Assert.Equal((TransitionStage.Armed, 96), (sim.Conductor.Stage, sim.Last.FromBar));
    }

    [Fact]
    public void A_jump_back_out_of_the_pre_roll_plans_the_same_bars_again()
    {
        var sim = Queued();
        double cue = sim.B.PlaybackSeconds;
        sim.RunUntilA(94.5);
        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);

        sim.Jump(0, -10);
        sim.Step();

        Assert.Equal((TransitionStage.Armed, 96, 16, 16), (sim.Last.Stage, sim.Last.FromBar, sim.Last.ToBar, sim.Last.LengthBars));
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Equal(cue, sim.B.PlaybackSeconds, 3);
    }

    [Fact]
    public void A_jump_past_the_planned_bar_takes_the_next_phrase_line_and_a_jump_back_the_planned_one_again()
    {
        var sim = Queued();
        sim.Step();

        sim.Jump(0, 10);
        sim.Step();
        Assert.Equal((TransitionStage.Armed, 104, 16, 16), (sim.Last.Stage, sim.Last.FromBar, sim.Last.ToBar, sim.Last.LengthBars));

        sim.Jump(0, -30);
        sim.Step();
        Assert.Equal((TransitionStage.Armed, 96), (sim.Last.Stage, sim.Last.FromBar));
    }

    [Fact]
    public void Pressing_again_cancels_and_the_next_press_has_the_plan_again()
    {
        var sim = Queued();
        sim.Queue();
        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
        Assert.Equal(TransitionLength.Auto, sim.Settings.Current.Length);

        sim.Queue();

        Assert.Equal((TransitionStage.Armed, 96), (sim.Last.Stage, sim.Last.FromBar));
        Assert.Equal(Planned, sim.Settings.Current);
    }

    [Fact]
    public void The_DJs_change_in_the_editor_wins_over_the_plan_and_survives_a_jump()
    {
        var sim = Queued();

        sim.Settings.Change(Planned with { Length = TransitionLength.Eight });
        sim.Step();
        sim.Jump(0, 10);
        sim.Step();

        Assert.Equal((104, 8), (sim.Last.FromBar, sim.Last.LengthBars));
    }

    [Fact]
    public void An_offer_that_changes_after_the_press_leaves_the_queued_transition_alone()
    {
        var sim = Queued();

        sim.PlannedJoins.Offer(Join with { FromBar = 120 });
        sim.RunUntilA(96);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);

        sim = Queued();
        sim.PlannedJoins.Offer(null);
        sim.RunUntilA(96);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
    }
}
