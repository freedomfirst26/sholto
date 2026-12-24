using Microsoft.Extensions.Options;
using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>A plan made for a set list's join: its own bars, the phrase queue's refusals.</summary>
public class PlannedJoinPlanTests
{
    // Neither bar is on a phrase line, so a plan that used the lines would show.
    private static readonly PlannedJoin Join = new(ToDeck: 1, FromBar: 21, ToBar: 3, default);

    private static TransitionSim Sim(double barA, double bpmB = 124)
    {
        var sim = new TransitionSim(bpmB: bpmB);
        sim.PlaceA(barA);
        sim.PlaceB(32);
        return sim;
    }

    private static TransitionPlanOutcome Plan(TransitionSim sim) =>
        new TransitionPlanFactory(sim.Decks, sim.Bars, sim.Lines, Options.Create(new TransitionOptions())).Create(1, Join);

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10)]
    [InlineData(20.9)]   // under four beats away: a planned bar has no shortest lead
    public void Uses_the_joins_own_bars_and_carries_the_join(double barA) =>
        Assert.Equal(new TransitionPlanOutcome(new TransitionPlan(0, 1, 21, 3, Join), TransitionRefusal.None), Plan(Sim(barA)));

    [Theory]
    [InlineData(21, 24)]
    [InlineData(22, 24)]
    [InlineData(40, 48)]
    public void On_or_past_the_leave_bar_the_next_phrase_line_takes_its_place_and_the_entry_stays(double barA, int fromBar) =>
        Assert.Equal(new TransitionPlanOutcome(new TransitionPlan(0, 1, fromBar, 3, Join), TransitionRefusal.None), Plan(Sim(barA)));

    [Fact]
    public void Is_refused_for_the_phrase_queues_reasons()
    {
        Assert.Equal(TransitionRefusal.TempoOutOfReach, Plan(Sim(10, bpmB: 130)).Why);
        Assert.Equal(TransitionRefusal.NoPhrases, Plan(Sim(TransitionSim.TrackBars - 5)).Why);

        var corrected = Sim(10);
        corrected.B.HalveBpm();
        Assert.Equal(TransitionRefusal.TempoOutOfReach, Plan(corrected).Why);

        var paused = Sim(10);
        paused.PlaceA(10, playing: false);
        Assert.Equal(TransitionRefusal.OtherNotPlaying, Plan(paused).Why);
    }
}
