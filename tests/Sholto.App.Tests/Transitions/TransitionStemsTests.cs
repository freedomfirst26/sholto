using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The stems the DJ picked: deck A (0) loses its vocals and deck B (1) comes in without its drums. IN is A's bar 16
/// and OUT its bar 24. Stem order is drums, vocals, instrumental.</summary>
public class TransitionStemsTests
{
    private const int Drums = 0;
    private const int Vocals = 1;

    private static TransitionSim Queued(TransitionStemMove move)
    {
        var sim = new TransitionSim();
        sim.GiveStems(0);
        sim.GiveStems(1);
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Settings.Change(new TransitionSettings(TransitionLength.Auto, move,
            Out: new TransitionDeckSettings(Drums: true, Vocals: false, Instrumental: true),
            In: new TransitionDeckSettings(Drums: false, Vocals: true, Instrumental: true)));
        sim.Queue();
        return sim;
    }

    [Fact]
    public void Switch_turns_the_outgoing_stem_off_at_IN_and_the_incoming_one_on_at_OUT()
    {
        var sim = Queued(TransitionStemMove.Switch);

        sim.RunUntilA(15.95);
        AssertStems(sim, a: [true, true, true], b: [false, true, true]);
        sim.RunUntilA(16.05);
        AssertStems(sim, a: [true, false, true], b: [false, true, true]);
        sim.RunUntilA(23.9);
        AssertStems(sim, a: [true, false, true], b: [false, true, true]);
        sim.RunUntilA(24);

        AssertStems(sim, a: [true, false, true], b: [true, true, true]);
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.Equal([1, 1, 1], sim.StemCaps(1));
    }

    [Fact]
    public void Ride_moves_the_levels_evenly_from_IN_to_OUT()
    {
        var sim = Queued(TransitionStemMove.Ride);

        sim.RunUntilA(15.95);
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.Equal([0, 1, 1], sim.StemCaps(1));
        foreach (double at in new[] { 18.0, 20.0, 22.0 })
        {
            sim.RunUntilA(at);
            double done = (sim.Bars.Bar(0) - 16) / 8;
            Assert.Equal(1 - done, sim.StemCaps(0)[Vocals], 6);
            Assert.Equal(done, sim.StemCaps(1)[Drums], 6);
        }
        AssertStems(sim, a: [true, true, true], b: [true, true, true]);
        sim.RunUntilA(24);

        // No cap is left; the stem that left is off on the deck's own switch, where the DJ sees it.
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.Equal([1, 1, 1], sim.StemCaps(1));
        AssertStems(sim, a: [true, false, true], b: [true, true, true]);
    }

    [Theory]
    [InlineData(TransitionStemMove.Switch)]
    [InlineData(TransitionStemMove.Ride)]
    public void Cancelling_before_the_line_puts_every_stem_back(TransitionStemMove move)
    {
        var sim = Queued(move);
        sim.RunUntilA(14.5);

        sim.Queue();   // again: cancel

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        AssertUntouched(sim);
        Assert.False(sim.B.HeldForStart);
    }

    [Fact]
    public void Changing_the_editor_in_the_pre_roll_puts_a_stem_back()
    {
        var sim = Queued(TransitionStemMove.Switch);
        sim.RunUntilA(14.5);
        Assert.False(sim.StemsOn(1)[Drums]);

        sim.Settings.Change(sim.Settings.Current with { In = sim.Settings.Current.In with { Drums = true } });
        sim.Step();

        Assert.True(sim.StemsOn(1)[Drums]);
    }

    [Fact]
    public void Pressing_the_pad_of_a_stem_that_went_off_brings_it_back_for_good()
    {
        var sim = Queued(TransitionStemMove.Switch);
        sim.RunUntilA(18);

        sim.PressStemPad(0, Vocals);
        sim.RunUntilA(26);

        AssertStems(sim, a: [true, true, true], b: [true, true, true]);
    }

    [Fact]
    public void A_pad_pressed_twice_on_the_incoming_deck_stays_as_the_DJ_left_it()
    {
        var sim = Queued(TransitionStemMove.Switch);
        sim.RunUntilA(18);

        sim.PressStemPad(1, Drums);
        sim.Step();
        sim.PressStemPad(1, Drums);
        sim.RunUntilA(26);

        Assert.False(sim.StemsOn(1)[Drums]);
    }

    [Fact]
    public void Moving_a_stem_level_lets_the_ride_go_at_once()
    {
        var sim = Queued(TransitionStemMove.Ride);
        sim.RunUntilA(20);
        Assert.InRange(sim.StemCaps(0)[Vocals], 0.4, 0.6);

        sim.A.VocalsLevel = 0.7;
        sim.Step();
        Assert.Equal(1, sim.StemCaps(0)[Vocals]);
        sim.RunUntilA(26);

        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.True(sim.StemsOn(0)[Vocals]);
        Assert.Equal(0.7, sim.A.VocalsLevel);
    }

    [Fact]
    public void A_stem_the_DJ_already_had_off_stays_off()
    {
        var sim = Queued(TransitionStemMove.Switch);
        sim.PressStemPad(1, Drums);

        sim.RunUntilA(26);

        Assert.False(sim.StemsOn(1)[Drums]);
    }

    [Theory]
    [InlineData(17.5, true, false)]    // near IN: A's vocals still mostly there, B's drums hardly
    [InlineData(22.5, false, true)]    // near OUT: the other way round
    public void Taking_over_during_a_ride_settles_each_stem_on_the_nearer_side(double atBar, bool vocalsA, bool drumsB)
    {
        var sim = Queued(TransitionStemMove.Ride);
        sim.RunUntilA(atBar);

        sim.Loop(0);
        sim.Step();

        Assert.Equal(TransitionStage.Cancelled, sim.Conductor.Stage);
        AssertStems(sim, a: [true, vocalsA, true], b: [drumsB, true, true]);
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.Equal([1, 1, 1], sim.StemCaps(1));
    }

    [Fact]
    public void Taking_over_after_a_switch_leaves_what_is_heard()
    {
        var sim = Queued(TransitionStemMove.Switch);
        sim.RunUntilA(18);

        sim.Loop(0);
        sim.Step();

        AssertStems(sim, a: [true, false, true], b: [false, true, true]);
    }

    [Fact]
    public void The_defaults_move_no_stem()
    {
        var sim = new TransitionSim();
        sim.GiveStems(0);
        sim.GiveStems(1);
        sim.PlaceA(10);
        sim.PlaceB(32);
        sim.Queue();

        for (int bar = 14; bar < 26; bar++)
        {
            sim.RunUntilA(bar);
            AssertUntouched(sim);
        }
    }

    private static void AssertStems(TransitionSim sim, bool[] a, bool[] b)
    {
        Assert.Equal(a, sim.StemsOn(0));
        Assert.Equal(b, sim.StemsOn(1));
    }

    private static void AssertUntouched(TransitionSim sim)
    {
        AssertStems(sim, [true, true, true], [true, true, true]);
        Assert.Equal([1, 1, 1], sim.StemCaps(0));
        Assert.Equal([1, 1, 1], sim.StemCaps(1));
    }
}
