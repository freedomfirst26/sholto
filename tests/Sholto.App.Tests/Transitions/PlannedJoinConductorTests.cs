using Sholto.App.Transitions;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The conductor on a set list's join: deck A (0) leaves at bar 96, deck B (1) enters at its bar 0, over 16 bars.
/// Both decks at 124 BPM unless stated.</summary>
public class PlannedJoinConductorTests
{
    // One frame at 124 BPM is 0.0083 bar; a position checked on a frame boundary is within that.
    private const double FrameBars = 0.01;

    private static readonly PlannedJoin Join = new(FromBar: 96, ToBar: 0, LengthBars: 16, JoinStyle.Blend);

    private static TransitionSim Armed(double barA = 90, double barB = 4, double bpmB = 124, PlannedJoin? join = null)
    {
        var sim = new TransitionSim(bpmB: bpmB, trackBars: 184);
        sim.PlaceA(barA);
        sim.PlaceB(barB);
        sim.Conductor.Arm(1, join ?? Join);
        return sim;
    }

    private static void AssertBothPlayOn(TransitionSim sim)
    {
        int seeks = sim.Seeks.Count;
        double a = sim.Bars.Bar(0), b = sim.Bars.Bar(1);
        sim.Run(1);
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal(1, sim.B.AutomationGain);
        Assert.True(sim.Bars.Bar(0) > a);
        Assert.True(sim.Bars.Bar(1) > b);
        Assert.Equal(seeks, sim.Seeks.Count);
    }

    [Fact]
    public void Opens_on_the_planned_bar_runs_the_window_and_ends()
    {
        var sim = Armed();
        Assert.Equal(TransitionStage.Armed, sim.Last.Stage);
        Assert.Equal((96, 0, 16, 6), (sim.Last.FromBar, sim.Last.ToBar, sim.Last.LengthBars, sim.Last.BarsToGo));

        sim.RunUntilA(95.98);
        Assert.NotEqual(TransitionStage.Running, sim.Conductor.Stage);
        sim.RunUntilA(96);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal(1, sim.B.AutomationGain);
        Assert.InRange(sim.Bars.Bar(1), -FrameBars, 2 * FrameBars);
        sim.RunUntilA(111.98);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        sim.RunUntilA(112);
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.InRange(sim.Bars.Bar(1) - 16, -FrameBars, 2 * FrameBars);
        AssertBothPlayOn(sim);
    }

    [Fact]
    public void Pre_rolls_silently_two_bars_before_a_planned_bar_off_the_phrase_lines()
    {
        var sim = Armed(join: new PlannedJoin(97, 11, 4, JoinStyle.Cut));

        sim.RunUntilA(94.95);
        Assert.False(sim.B.Loading.IsPlaying);
        sim.RunUntilA(95);

        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);
        Assert.Equal(0, sim.B.AutomationGain);
        Assert.InRange(sim.Bars.Bar(1), 9 - FrameBars, 9 + FrameBars);
        sim.RunUntilA(97);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(11, sim.Bars.Bar(1), 1);
        sim.RunUntilA(101);
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
    }

    [Fact]
    public void Counts_the_window_down_from_16_to_0()
    {
        var sim = Armed();

        sim.RunUntilA(112);

        var shown = sim.Events.Where(e => e.Stage is TransitionStage.Running or TransitionStage.Done)
            .Select(e => e.BarsToGo).Distinct();
        Assert.Equal(Enumerable.Range(0, 17).Reverse(), shown);
        Assert.Equal((TransitionStage.Done, 0), (sim.Last.Stage, sim.Last.BarsToGo));
    }

    [Fact]
    public void Matches_the_incoming_tempo()
    {
        var sim = Armed(bpmB: 120);

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(124, sim.B.EffectiveBpm, 2);
    }

    [Fact]
    public void Past_the_planned_bar_is_refused()
    {
        var sim = Armed(barA: 97);

        Assert.Equal(TransitionStage.Refused, sim.Last.Stage);
        Assert.Equal(TransitionRefusal.LinePassed, sim.Last.Why);
        Assert.Equal(TransitionRefusal.LinePassed, sim.Conductor.Why);
        Assert.False(sim.B.Loading.IsPlaying);
    }

    [Theory]
    [InlineData(-3)]
    [InlineData(-40)]
    public void A_jump_back_while_armed_keeps_the_planned_bar(double bars)
    {
        var sim = Armed();
        sim.Step();

        sim.Jump(0, bars);
        sim.RunUntilA(90);

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(96, sim.Last.FromBar);
        Assert.Equal(1, sim.Logs.Lines.Count(l => l.Message.StartsWith("plan:")));
    }

    [Fact]
    public void A_jump_back_out_of_pre_roll_plans_the_same_bars_again()
    {
        var sim = Armed(join: Join with { ToBar = 16 });
        double cue = sim.B.PlaybackSeconds;
        sim.RunUntilA(94.5);
        Assert.Equal(TransitionStage.PreRoll, sim.Conductor.Stage);

        sim.Jump(0, -10);
        sim.Step();

        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal((96, 16, 16), (sim.Last.FromBar, sim.Last.ToBar, sim.Last.LengthBars));
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Equal(cue, sim.B.PlaybackSeconds, 3);
    }

    [Fact]
    public void A_jump_past_the_planned_bar_is_refused_not_moved_to_a_phrase_line()
    {
        var sim = Armed();
        sim.Step();

        sim.Jump(0, 10);
        sim.Step();

        Assert.Equal(TransitionStage.Refused, sim.Conductor.Stage);
        Assert.Equal(TransitionRefusal.LinePassed, sim.Conductor.Why);
        Assert.False(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void A_jog_before_the_bar_cancels_and_puts_the_incoming_deck_back_on_its_cue()
    {
        var sim = Armed(join: Join with { ToBar = 16 });
        double cue = sim.B.PlaybackSeconds;
        sim.RunUntilA(95);
        Assert.True(sim.B.Loading.IsPlaying);

        sim.Jog(0);
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        Assert.False(sim.B.Loading.IsPlaying);
        Assert.Equal(cue, sim.B.PlaybackSeconds, 3);
        Assert.Equal(1, sim.B.AutomationGain);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void A_jog_in_the_window_ends_it_and_leaves_both_decks_alone(int deck)
    {
        var sim = Armed();
        sim.RunUntilA(100);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        int seeks = sim.Seeks.Count;

        sim.Jog(deck);
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Last.Stage);
        Assert.True(sim.A.Loading.IsPlaying);
        Assert.Equal(seeks, sim.Seeks.Count);
        AssertBothPlayOn(sim);
    }

    [Fact]
    public void The_outgoing_deck_stopping_in_the_window_ends_it_and_the_incoming_plays_on()
    {
        var sim = Armed();
        sim.RunUntilA(104);
        int seeks = sim.Seeks.Count;

        sim.PortsA.Spy.Pause();
        sim.Step();

        Assert.Equal(TransitionStage.Done, sim.Last.Stage);
        Assert.False(sim.A.Loading.IsPlaying);
        sim.Run(1);
        Assert.True(sim.B.Loading.IsPlaying);
        Assert.Equal(1, sim.B.AutomationGain);
        Assert.Equal(seeks, sim.Seeks.Count);
    }

    [Fact]
    public void Pressing_the_queued_deck_again_cancels()
    {
        var sim = Armed();

        sim.Queue();

        Assert.Equal(TransitionStage.Cancelled, sim.Last.Stage);
        Assert.False(sim.B.Loading.IsPlaying);
    }

    [Fact]
    public void Cancel_drops_only_the_armed_deck()
    {
        var sim = Armed();

        sim.Conductor.Cancel(0);
        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        sim.Conductor.Cancel(1);
        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
    }

    [Fact]
    public void Arm_is_ignored_while_one_is_armed_or_in_pre_roll_or_running()
    {
        var other = new PlannedJoin(120, 8, 4, JoinStyle.Cut);
        var sim = Armed(join: Join with { ToBar = 16 });

        foreach (var (bar, stage) in new[] { (91.0, TransitionStage.Armed), (95.0, TransitionStage.PreRoll), (100.0, TransitionStage.Running) })
        {
            sim.RunUntilA(bar);
            sim.Conductor.Arm(1, other);
            Assert.Equal(stage, sim.Conductor.Stage);
            Assert.Equal(96, sim.Last.FromBar);
        }
    }

    [Fact]
    public void Arm_works_again_after_a_refusal_and_after_a_cancel()
    {
        var sim = Armed(barA: 97);
        Assert.Equal(TransitionStage.Refused, sim.Conductor.Stage);

        sim.PlaceA(90);
        sim.Conductor.Arm(1, Join);
        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        Assert.Equal(TransitionRefusal.None, sim.Conductor.Why);

        sim.Conductor.Cancel(1);
        sim.Conductor.Arm(1, Join);
        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
    }
}
