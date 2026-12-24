using Sholto.App.Transitions;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.Transitions;

/// <summary>Phase 1's gate: the incoming deck silent through the pre-roll, open on the line.</summary>
public class GateAutomationTests
{
    [Fact]
    public void Begin_silences_and_advance_opens()
    {
        var sim = new TransitionSim();
        var gate = new GateAutomation(sim.Decks);
        var plan = new TransitionPlan(0, 1, 16, 32);

        gate.Begin(plan);
        Assert.Equal(0, sim.B.AutomationGain);
        Assert.Equal(1, sim.A.AutomationGain);

        Assert.True(gate.Advance(plan, 0));
        Assert.Equal(1, sim.B.AutomationGain);
        Assert.Equal(0, gate.LengthBars(plan));
    }

    /// <summary>The conductor reads the line up to a hair early.</summary>
    [Fact]
    public void Without_a_window_it_is_over_as_soon_as_the_line_is_read()
    {
        var sim = new TransitionSim();
        var gate = new GateAutomation(sim.Decks);

        Assert.True(gate.Advance(new TransitionPlan(0, 1, 16, 32), -0.0005));
    }

    [Fact]
    public void A_planned_join_keeps_the_window_open_for_its_length()
    {
        var sim = new TransitionSim();
        var gate = new GateAutomation(sim.Decks);
        var plan = new TransitionPlan(0, 1, 16, 32, new PlannedJoin(16, 32, 8, JoinStyle.Blend));

        gate.Begin(plan);

        Assert.Equal(8, gate.LengthBars(plan));
        Assert.False(gate.Advance(plan, 0));
        Assert.Equal(1, sim.B.AutomationGain);
        Assert.False(gate.Advance(plan, 7.99));
        Assert.True(gate.Advance(plan, 8));
        Assert.Equal(1, sim.A.AutomationGain);
    }

    [Fact]
    public void Abort_opens_the_incoming_deck()
    {
        var sim = new TransitionSim();
        var gate = new GateAutomation(sim.Decks);
        var plan = new TransitionPlan(0, 1, 16, 32);

        gate.Begin(plan);
        gate.Abort(plan);

        Assert.Equal(1, sim.B.AutomationGain);
    }
}
