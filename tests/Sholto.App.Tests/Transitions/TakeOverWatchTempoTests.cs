using Microsoft.Extensions.Options;
using Sholto.App.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>What counts as the DJ taking the incoming deck's tempo once the lock between the decks is open.</summary>
public class TakeOverWatchTempoTests
{
    private static readonly TransitionPlan Plan = new(0, 1, 16, 0);

    private static (TransitionSim Sim, TakeOverWatch Watch) AtTheLine()
    {
        var sim = new TransitionSim();
        var watch = new TakeOverWatch(sim.Decks, sim.Recency, sim.Clock, Options.Create(new TransitionOptions()));
        watch.BaselineTempo(Plan);
        return (sim, watch);
    }

    [Fact]
    public void A_half_correction_is_not_a_new_tempo()
    {
        var (sim, watch) = AtTheLine();

        sim.B.HalveBpm();

        Assert.False(watch.TookTempo(Plan, locked: false));
    }

    [Fact]
    public void A_chosen_bpm_is_a_new_tempo()
    {
        var (sim, watch) = AtTheLine();

        Assert.True(sim.B.SetEffectiveBpm(122.5));

        Assert.True(watch.TookTempo(Plan, locked: false));
    }
}
