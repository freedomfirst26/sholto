using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Music.Tests;

public class CommonTimeTests
{
    [Fact]
    public void A_bar_is_four_beats() => Assert.Equal(4, CommonTime.BeatsPerBar);

    /// <summary>Sholto.Data references nothing, so the loop Command keeps a four of its own. This holds the two together.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(32)]
    public void The_loop_command_counts_the_same_beats_in_a_bar(int bars)
    {
        var loop = new ToggleBeatLoop(0, bars, new Origin(InterfaceIds.Bench, "test", "loop"));

        Assert.Equal(bars * CommonTime.BeatsPerBar, loop.LengthBeats);
    }
}
