namespace Sholto.App.Tests.Transitions;

/// <summary>Bars and phrase lines are read from the deck's current grid.</summary>
public class PhraseLinesTests
{
    [Fact]
    public void Lines_follow_a_grid_nudge()
    {
        var sim = new TransitionSim();
        sim.PlaceA(10.0);
        double before = sim.Bars.Bar(0);
        double halfBar = 4 * 60.0 / 124 / 2;

        sim.SetGrid(0, 124, TransitionSim.FirstDownbeatSec + halfBar);

        Assert.Equal(before - 0.5, sim.Bars.Bar(0), 6);
        Assert.Equal(16, sim.Lines.NextLine(0, sim.Bars.Bar(0), 1));
    }

    [Fact]
    public void Next_line_and_line_before_respect_the_phase_bar()
    {
        var sim = new TransitionSim(phaseBarA: 4);

        Assert.Equal(12, sim.Lines.NextLine(0, 5.0, 0));
        Assert.Equal(4, sim.Lines.LineAtOrBefore(0, 11.9));
        Assert.Null(sim.Lines.LineAtOrBefore(0, 3.9));
    }
}
