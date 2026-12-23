using Sholto.App.Transitions;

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
