using Sholto.Interface.Bench.Scratch;

namespace Sholto.Interface.Bench.Tests.Scratch;

/// <summary>Pins the scratch probe's defaults.</summary>
public class ScratchProbeOptionsDefaultsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new ScratchProbeOptions();

        Assert.Equal(0.5, o.LeadSeconds);
        Assert.Equal(0.3, o.CalibrationSeconds);
        Assert.Equal(0.5, o.TailSeconds);
        Assert.Equal(150, o.SettleMs);
        Assert.Equal(0.25, o.StallFraction);
        Assert.Equal(0.05, o.StopFraction);
        Assert.Equal(48, o.BlockFrames);
        Assert.Equal(30, o.TrackSeconds);
    }
}
