using Sholto.App.Audio.BeatFx;

namespace Sholto.App.Audio.Tests.BeatFx;

public sealed class BeatFxRackOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new BeatFxRackOptions();
        Assert.Equal(8.0, o.TailSeconds);
        Assert.Equal(0.3, o.ReverbMinSeconds);
        Assert.Equal(12.0, o.ReverbMaxSeconds);
        Assert.Equal(0.4, o.ReverbDamping);
        Assert.Equal(0.35, o.ReverbWetGain);
        Assert.Equal(0.1, o.ReverbInputGain);
        Assert.Equal(0.3, o.FlangerMinDelayMs);
        Assert.Equal(4.0, o.FlangerMaxDelayMs);
        Assert.Equal(0.5, o.FlangerFeedback);
        Assert.Equal(1.5, o.FilterResonance);
        Assert.Equal(150.0, o.FilterMinHz);
        Assert.Equal(10000.0, o.FilterMaxHz);
    }
}
