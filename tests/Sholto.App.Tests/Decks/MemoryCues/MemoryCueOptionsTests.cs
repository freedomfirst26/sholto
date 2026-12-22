using Sholto.App.Decks.MemoryCues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Decks.MemoryCues;

/// <summary>The memory cue options keep their documented defaults.</summary>
public class MemoryCueOptionsTests
{
    [Fact]
    public void MemoryCueOptionsDefaults()
    {
        var options = new MemoryCueOptions();

        Assert.True(options.SnapToBeat);
        Assert.Equal(CueColour.Red, options.DefaultCueColour);
        Assert.Equal(CueColour.Orange, options.DefaultLoopColour);
        Assert.Equal(0.05, options.CallToleranceSec);
    }
}
