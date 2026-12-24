namespace Sholto.App.Tests.Transitions;

public class DeckBarsTests
{
    private readonly TransitionSim _sim = new(bpmA: 120);

    [Fact]
    public void The_first_downbeat_is_bar_0_and_earlier_is_negative()
    {
        _sim.PlaceA(0, playing: false);
        Assert.Equal(0, _sim.Bars.Bar(0), 9);

        _sim.PortsA.ScriptedPlayhead.PositionFrames = 0;
        Assert.Equal(-0.25, _sim.Bars.Bar(0), 9);   // half a second before it, at 2 s a bar
    }

    [Fact]
    public void Seconds_places_a_bar_on_the_decks_own_grid()
    {
        Assert.Equal(32.5, _sim.Bars.Seconds(0, 16), 9);
        Assert.Equal(4, _sim.Bars.BeatsPerBar(0));
    }

    [Fact]
    public void Without_a_grid_the_deck_is_at_bar_0_wherever_it_is()
    {
        _sim.SetGrid(0, 0, 0);
        _sim.PortsA.ScriptedPlayhead.PositionFrames = 480_000;

        Assert.Equal(0, _sim.Bars.Bar(0));
    }
}
