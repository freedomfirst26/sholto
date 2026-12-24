using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>How long Auto makes a transition: deck A leaves on its bar 16, deck B comes in on its bar 0. Each track is given
/// as the bars its sections end on.</summary>
public class TransitionLengthsTests
{
    private static TransitionSim Queued(int[]? endsA, int[]? endsB)
    {
        var sim = new TransitionSim(endsA: endsA, endsB: endsB);
        sim.PlaceA(10);
        sim.PlaceB(0);
        sim.Queue();
        return sim;
    }

    private static int Auto(int[]? endsA, int[]? endsB) => Queued(endsA, endsB).Last.LengthBars;

    [Theory]
    [InlineData(20, 4)]
    [InlineData(24, 8)]
    [InlineData(32, 16)]
    [InlineData(48, 32)]
    public void Two_phrases_that_end_together_set_the_length(int endA, int length) =>
        Assert.Equal(length, Auto([endA, 70], [length, 70]));

    [Fact]
    public void The_outgoing_track_may_change_section_on_the_way_when_both_change_at_the_end() =>
        Assert.Equal(16, Auto([24, 32, 70], [16, 70]));

    [Theory]
    [InlineData(24, 32, 8)]    // the outgoing section ends first, after 8
    [InlineData(48, 16, 16)]   // the incoming one ends first, after 16
    [InlineData(40, 24, 16)]   // both after 24, which is not a choice: the longest before it
    [InlineData(28, 32, 8)]    // after 12
    [InlineData(70, 64, 32)]   // both far off: the longest there is
    public void Otherwise_the_longest_that_ends_before_either_section_does(int endA, int endB, int length) =>
        Assert.Equal(length, Auto([endA, 70], [endB, 70]));

    [Fact]
    public void One_known_track_decides_alone()
    {
        Assert.Equal(16, Auto([32, 70], null));
        Assert.Equal(16, Auto(null, [16, 70]));
    }

    [Fact]
    public void Without_sections_it_is_one_phrase() => Assert.Equal(8, Auto(null, null));

    [Fact]
    public void It_ends_before_the_track_does()
    {
        // Deck A's phrase lines are bars 3, 11, ... 67; from the last one there is less than a phrase left.
        var sim = new TransitionSim(phaseBarA: 3);
        sim.PlaceA(61);
        sim.PlaceB(0);
        sim.Queue();

        Assert.Equal(67, sim.Last.FromBar);
        Assert.Equal(4, sim.Last.LengthBars);
    }

    [Theory]
    [InlineData(TransitionLength.Four, 4)]
    [InlineData(TransitionLength.Eight, 8)]
    [InlineData(TransitionLength.Sixteen, 16)]
    [InlineData(TransitionLength.ThirtyTwo, 32)]
    public void The_DJs_own_length_wins_and_auto_is_still_told(TransitionLength length, int bars)
    {
        var sim = Queued([32, 70], [16, 70]);

        sim.Settings.Change(sim.Settings.Current with { Length = length });
        sim.Step();

        Assert.Equal(bars, sim.Last.LengthBars);
        Assert.Equal(16, sim.Last.AutoLengthBars);
    }

    [Fact]
    public void The_count_goes_to_IN_and_then_to_OUT()
    {
        var sim = Queued([32, 70], [16, 70]);
        Assert.Equal(6, sim.Last.BarsToGo);

        sim.RunUntilA(16.1);
        Assert.Equal(TransitionStage.Running, sim.Last.Stage);
        Assert.Equal(16, sim.Last.BarsToGo);
        sim.RunUntilA(31.3);
        Assert.Equal(1, sim.Last.BarsToGo);
        Assert.Equal(3, sim.Last.BeatsToGo);
        sim.RunUntilA(32);

        Assert.Equal(TransitionStage.Done, sim.Last.Stage);
        Assert.Equal(0, sim.Last.LengthBars);
    }

    [Fact]
    public void The_length_is_settled_on_the_line()
    {
        var sim = Queued(null, null);
        sim.RunUntilA(17);

        sim.Settings.Change(sim.Settings.Current with { Length = TransitionLength.ThirtyTwo });
        sim.Step();

        Assert.Equal(8, sim.Last.LengthBars);
    }
}
