using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>A phrase transition locks the decks with the same call as BEAT SYNC, so it runs the same with Magnalock off.</summary>
public class TransitionMagnalockOffTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "magnalock");

    private static TransitionSim Run(bool on)
    {
        var sim = new TransitionSim(bpmB: 126);
        if (!on) sim.Magnalock.Handle(new ToggleMagnalock(Origin));
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Queue();
        sim.RunUntilA(16.5);
        return sim;
    }

    [Fact]
    public void The_transition_is_the_same_with_it_off()
    {
        var on = Run(true);
        var off = Run(false);

        Assert.True(off.Magnet.IsLocked);
        Assert.Equal(on.Events, off.Events);
        Assert.Equal(on.Seeks, off.Seeks);
        Assert.Equal(on.Bars.Bar(1), off.Bars.Bar(1), 6);
        Assert.Equal(on.B.EffectiveBpm, off.B.EffectiveBpm, 6);
    }

    [Fact]
    public void Switching_it_off_half_way_does_not_disturb_the_transition()
    {
        var on = Run(true);
        var sim = new TransitionSim(bpmB: 126);
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Queue();
        sim.RunUntilA(15.5);
        sim.Magnalock.Handle(new ToggleMagnalock(Origin));
        sim.RunUntilA(16.5);

        Assert.True(sim.Magnet.IsLocked);
        Assert.Equal(on.Last.Stage, sim.Last.Stage);
        Assert.Equal(on.Bars.Bar(1), sim.Bars.Bar(1), 2);
    }
}
