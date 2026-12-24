using Microsoft.Extensions.Options;
using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>Where a phrase transition leaves the playing deck A and which bar of the paused deck B lands there,
/// and when it is refused. Both decks at 124 BPM with phrase lines every 8 bars from bar 0 unless stated.</summary>
public class TransitionPlanFactoryTests
{
    private static TransitionPlanOutcome Plan(TransitionSim sim) =>
        new TransitionPlanFactory(sim.Decks, sim.Bars, sim.Lines, Options.Create(new TransitionOptions())).Create(1);

    private static TransitionPlan Planned(double barA, double barB, int phaseBarB = 0)
    {
        var sim = new TransitionSim(phaseBarB: phaseBarB);
        sim.PlaceA(barA);
        sim.PlaceB(barB);
        var outcome = Plan(sim);
        Assert.Equal(TransitionRefusal.None, outcome.Why);
        return Assert.IsType<TransitionPlan>(outcome.Plan);
    }

    private static void AssertRefused(TransitionSim sim, TransitionRefusal why)
    {
        var outcome = Plan(sim);
        Assert.Null(outcome.Plan);
        Assert.Equal(why, outcome.Why);
    }

    [Fact]
    public void Exit_is_the_next_phrase_line()
    {
        var plan = Planned(10.0, 0);
        Assert.Equal(new TransitionPlan(0, 1, 16, 0), plan);
    }

    [Fact]
    public void Exit_skips_a_line_closer_than_four_beats() => Assert.Equal(24, Planned(15.2, 0).FromBar);

    [Fact]
    public void Exit_four_beats_ahead_takes_that_line() => Assert.Equal(16, Planned(15.0, 0).FromBar);

    [Fact]
    public void Entry_snaps_back_to_the_phrase_line() => Assert.Equal(32, Planned(10.0, 33.5).ToBar);

    [Fact]
    public void Entry_a_beat_before_a_line_snaps_forward() => Assert.Equal(32, Planned(10.0, 31.8).ToBar);

    [Fact]
    public void Entry_before_the_first_line_uses_the_first_line() => Assert.Equal(2, Planned(10.0, 0.5, phaseBarB: 2).ToBar);

    [Fact]
    public void Refuses_when_a_deck_is_empty()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        sim.PortsB.ScriptedLoading.IsLoaded = false;
        AssertRefused(sim, TransitionRefusal.NotLoaded);
    }

    [Fact]
    public void Refuses_without_a_grid()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        sim.SetGrid(1, 0, TransitionSim.FirstDownbeatSec);
        AssertRefused(sim, TransitionRefusal.NoAnalysis);
    }

    [Fact]
    public void Refuses_when_the_other_deck_is_paused()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0, playing: false);
        sim.PlaceB(0);
        AssertRefused(sim, TransitionRefusal.OtherNotPlaying);
    }

    [Fact]
    public void Refuses_when_the_incoming_deck_plays()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        sim.PortsB.Spy.Play();
        sim.Decks.DeckFor(1).SyncPlayPosition();
        AssertRefused(sim, TransitionRefusal.AlreadyPlaying);
    }

    [Fact]
    public void Refuses_past_the_last_line()
    {
        var sim = new TransitionSim();
        sim.PlaceA(TransitionSim.TrackBars - 5);
        sim.PlaceB(0);
        AssertRefused(sim, TransitionRefusal.NoPhrases);
    }

    [Fact]
    public void Refuses_when_tempo_is_out_of_reach()
    {
        var sim = new TransitionSim(bpmA: 124, bpmB: 130);
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        AssertRefused(sim, TransitionRefusal.TempoOutOfReach);
    }

    // Both read 62 BPM, but a bar of deck A's grid lasts half a bar of deck B's, so "bar for bar" means nothing.
    [Fact]
    public void Refuses_when_only_one_deck_has_a_half_correction()
    {
        var sim = new TransitionSim(bpmA: 124, bpmB: 62);
        sim.A.HalveBpm();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        AssertRefused(sim, TransitionRefusal.TempoOutOfReach);
    }

    [Fact]
    public void Two_decks_with_the_same_correction_plan_as_without_it()
    {
        var sim = new TransitionSim();
        sim.A.HalveBpm();
        sim.B.HalveBpm();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        Assert.Equal(new TransitionPlan(0, 1, 16, 0), Plan(sim).Plan);
    }

    [Fact]
    public void Exit_holds_while_deck_a_plays_towards_the_line()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        sim.PlaceB(0);
        sim.Run(4 * 4 * 60.0 / 124);   // four bars on: bar 14
        Assert.Equal(16, Plan(sim).Plan?.FromBar);
    }
}
