using Sholto.App.Decks.Loops;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>The manual loop options keep their documented defaults.</summary>
public class ManualLoopOptionsTests
{
    [Fact]
    public void ManualLoopOptionsDefaults()
    {
        var options = new ManualLoopOptions();

        Assert.True(options.SnapToBeat);
        Assert.Equal(0.010, options.MinLengthSec);
        Assert.Equal(0.002, options.AdjustSecsPerTick);
    }
}
