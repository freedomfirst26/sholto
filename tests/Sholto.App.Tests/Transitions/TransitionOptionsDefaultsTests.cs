using Sholto.App.Transitions;

namespace Sholto.App.Tests.Transitions;

/// <summary>The phrase transition's timing options keep their documented defaults.</summary>
public class TransitionOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new TransitionOptions();

        Assert.Equal(2, options.PreRollBars);
        Assert.Equal(4, options.MinLeadBeats);
        Assert.Equal(1, options.EntrySnapBeats);
        Assert.Equal(0.5, options.BarCheckToleranceBars);
        Assert.Equal(1e-4, options.BarReadToleranceBars);
        Assert.Equal(0.01, options.TempoReachFraction);
        Assert.Equal(1, options.ArmedBlinkBeats);
        Assert.Equal(0.5, options.PreRollBlinkBeats);
        Assert.Equal(2, options.RefusedHoldSec);
    }
}
