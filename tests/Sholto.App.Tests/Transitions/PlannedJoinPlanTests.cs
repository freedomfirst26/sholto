using Microsoft.Extensions.Options;
using Sholto.App.Transitions;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>A plan made for a set list's join: its own bars, the phrase queue's refusals in the same order.</summary>
public class PlannedJoinPlanTests
{
    // Neither bar is on a phrase line, so a plan that used the lines would show.
    private static readonly PlannedJoin Join = new(FromBar: 21, ToBar: 3, LengthBars: 16, JoinStyle.Cut);

    private static TransitionSim Sim(double barA, double bpmB = 124)
    {
        var sim = new TransitionSim(bpmB: bpmB);
        sim.PlaceA(barA);
        sim.PlaceB(32);
        return sim;
    }

    private static TransitionPlanOutcome Plan(TransitionSim sim) =>
        new TransitionPlanFactory(sim.Decks, sim.Bars, sim.Lines, Options.Create(new TransitionOptions())).Create(1, Join);

    private static void AssertRefused(TransitionSim sim, TransitionRefusal why) =>
        Assert.Equal(new TransitionPlanOutcome(null, why), Plan(sim));

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10)]
    [InlineData(20.9)]   // under four beats away: a planned bar has no shortest lead
    public void Uses_the_joins_own_bars_and_carries_the_join(double barA) =>
        Assert.Equal(new TransitionPlanOutcome(new TransitionPlan(0, 1, 21, 3, Join), TransitionRefusal.None), Plan(Sim(barA)));

    [Theory]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(TransitionSim.TrackBars - 5)]
    public void Refuses_on_or_past_the_leave_bar(double barA) => AssertRefused(Sim(barA), TransitionRefusal.LinePassed);

    [Fact]
    public void Refuses_in_the_same_order_as_the_phrase_queue()
    {
        // Everything is wrong at once; each line puts one thing right.
        var sim = Sim(22, bpmB: 130);
        sim.PlaceA(22, playing: false);
        sim.PortsB.Spy.Play();
        sim.B.SyncPlayPosition();
        sim.SetGrid(1, 0, TransitionSim.FirstDownbeatSec);
        sim.PortsB.ScriptedLoading.IsLoaded = false;

        AssertRefused(sim, TransitionRefusal.NotLoaded);
        sim.PortsB.ScriptedLoading.IsLoaded = true;
        AssertRefused(sim, TransitionRefusal.NoAnalysis);
        sim.SetGrid(1, 130, TransitionSim.FirstDownbeatSec);
        AssertRefused(sim, TransitionRefusal.OtherNotPlaying);
        sim.PlaceA(22);
        AssertRefused(sim, TransitionRefusal.AlreadyPlaying);
        sim.PlaceB(32);
        AssertRefused(sim, TransitionRefusal.LinePassed);
        sim.PlaceA(10);
        AssertRefused(sim, TransitionRefusal.TempoOutOfReach);
    }
}
