using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>A BPM chosen on purpose around a phrase transition: deck A plays, deck B is brought in on its phrase line.</summary>
public class TransitionTempoTests
{
    // A held lock nudges the follower by up to 0.5 % to keep it in phase.
    private const double HoldNudgeBpm = 0.7;

    private static void Set(TransitionSim sim, int deck, double bpm) =>
        new SetTempoBpmHandler(sim.Decks, sim.Magnet).Handle(new SetTempoBpm(deck, bpm, new Origin(InterfaceIds.Bench, "test", "tempo")));

    private static TransitionSim Queued()
    {
        var sim = new TransitionSim(bpmB: 126);
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Queue();
        Assert.Equal(TransitionStage.Armed, sim.Conductor.Stage);
        return sim;
    }

    [Fact]
    public void After_a_finished_transition_the_incoming_deck_takes_a_new_tempo_and_keeps_it()
    {
        var sim = Queued();
        sim.RunUntilA(25);   // the blend ends at bar 24, where deck A stops
        Assert.Equal(TransitionStage.Done, sim.Conductor.Stage);
        Assert.Equal(124, sim.B.EffectiveBpm, HoldNudgeBpm);

        Set(sim, 1, 122.5);
        sim.Run(5);

        Assert.Equal(122.5, sim.B.EffectiveBpm, 3);
        Assert.False(sim.Magnet.IsLocked);
    }

    [Fact]
    public void A_bpm_chosen_for_the_incoming_deck_while_mixing_stays_and_the_blend_goes_on()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        Set(sim, 1, 122.5);
        sim.Run(1);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(122.5, sim.B.EffectiveBpm, 3);
        Assert.False(sim.Magnet.IsLocked);
        Assert.InRange(sim.B.AutomationGain, 0.01, 0.99);
    }

    [Fact]
    public void The_incoming_tempo_fader_wins_while_mixing()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        // Deck B plays at 124 of its 126 BPM, position 0.45: the fader passes it, which takes the tempo over.
        sim.B.SetTempoPosition(0.46);
        sim.Step();
        sim.B.SetTempoPosition(0.40);
        double chosen = sim.B.EffectiveBpm;
        int seeks = sim.Seeks.Count;
        sim.Run(1);

        Assert.Equal(126 * (1 - 0.2 * 0.16), chosen, 3);
        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(chosen, sim.B.EffectiveBpm, 3);
        Assert.Equal(seeks, sim.Seeks.Count);
    }

    [Fact]
    public void Setting_the_outgoing_deck_while_mixing_takes_the_incoming_one_along()
    {
        var sim = Queued();
        sim.RunUntilA(18);

        Set(sim, 0, 125);
        sim.Run(1);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(125, sim.B.EffectiveBpm, HoldNudgeBpm);
        Assert.True(sim.Magnet.IsLocked);
    }

    [Fact]
    public void Setting_the_outgoing_deck_while_queued_still_brings_the_other_in_at_the_same_tempo()
    {
        var sim = Queued();

        Set(sim, 0, 127);
        sim.RunUntilA(17);

        Assert.Equal(TransitionStage.Running, sim.Conductor.Stage);
        Assert.Equal(127, sim.A.EffectiveBpm, 3);
        Assert.Equal(127, sim.B.EffectiveBpm, HoldNudgeBpm);
        Assert.True(sim.Magnet.IsLocked);
    }
}
