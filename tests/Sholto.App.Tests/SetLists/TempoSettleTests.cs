using Microsoft.Extensions.Options;
using Sholto.App.SetLists;
using Sholto.App.Tests.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A 125 BPM song brought in at 124 settles back to 125 over 16 bars.</summary>
public class TempoSettleTests
{
    // The deck keeps its speed as a float.
    private const double Close = 1e-4;

    private static (TransitionSim Sim, TempoSettle Settle) Begun()
    {
        var sim = new TransitionSim(bpmA: 125);
        sim.PlaceA(4.5);
        sim.A.MatchEffectiveBpm(124);
        var settle = new TempoSettle(sim.Decks, Options.Create(new SetListOptions()));
        settle.Begin(0);
        return (sim, settle);
    }

    /// <summary>Play deck A to a bar and collect every tempo it goes through.</summary>
    private static List<double> RunTo(TransitionSim sim, TempoSettle settle, double bar)
    {
        var seen = new List<double> { sim.A.EffectiveBpm };
        while (sim.Bars.Bar(0) < bar)
        {
            sim.Step();
            settle.OnFrame();
            if (Math.Abs(sim.A.EffectiveBpm - seen[^1]) > Close) seen.Add(sim.A.EffectiveBpm);
        }
        return seen;
    }

    [Fact]
    public void Settles_in_one_equal_step_per_bar()
    {
        var (sim, settle) = Begun();

        var tempos = RunTo(sim, settle, 30);

        Assert.Equal(17, tempos.Count);
        for (int i = 0; i < tempos.Count; i++) Assert.Equal(124 + 0.0625 * i, tempos[i], Close);
    }

    [Fact]
    public void Nothing_moves_before_the_next_bar_line()
    {
        var (sim, settle) = Begun();

        Assert.Single(RunTo(sim, settle, 4.99));
        Assert.Equal(2, RunTo(sim, settle, 5.5).Count);
    }

    [Fact]
    public void Aims_at_the_tempo_with_the_half_or_double_choice()
    {
        var sim = new TransitionSim(bpmA: 62.5);
        sim.PlaceA(4.5);
        sim.A.DoubleBpm();
        double own = sim.A.EffectiveBpm;
        Assert.Equal(125, own, Close);
        sim.A.MatchEffectiveBpm(own * 0.99);
        var settle = new TempoSettle(sim.Decks, Options.Create(new SetListOptions()));
        settle.Begin(0);

        RunTo(sim, settle, 30);

        Assert.Equal(own, sim.A.EffectiveBpm, Close);
        Assert.Equal(0.5, sim.A.Tempo.TempoPosition, Close);
    }

    [Fact]
    public void A_hand_on_the_fader_ends_it()
    {
        var (sim, settle) = Begun();
        RunTo(sim, settle, 6.5);

        // The first move crosses the matched position, the second is where the DJ leaves it.
        sim.A.SetTempoPosition(0);
        sim.A.SetTempoPosition(1);
        double chosen = sim.A.EffectiveBpm;
        Assert.True(chosen > 126);
        RunTo(sim, settle, 30);

        Assert.Equal(chosen, sim.A.EffectiveBpm, Close);
    }

    [Fact]
    public void Stopping_the_deck_ends_it()
    {
        var (sim, settle) = Begun();
        RunTo(sim, settle, 6.5);
        sim.PortsA.Spy.Pause();
        settle.OnFrame();
        sim.PortsA.Spy.Play();

        Assert.Single(RunTo(sim, settle, 12));
    }

    [Fact]
    public void Cancel_leaves_the_tempo_where_it_is()
    {
        var (sim, settle) = Begun();
        RunTo(sim, settle, 6.5);

        settle.Cancel();

        Assert.Single(RunTo(sim, settle, 12));
    }
}
