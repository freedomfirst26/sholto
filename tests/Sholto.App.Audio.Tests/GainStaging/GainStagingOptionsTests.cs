using Xunit;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;

namespace Sholto.App.Audio.Tests.GainStaging;

public class GainStagingOptionsTests
{
    [Fact]
    public void Defaults_are_the_designed_staging()
    {
        var options = new GainStagingOptions();
        Assert.Equal(-6.0, options.HeadroomDb);
        Assert.Equal(-1.0, options.LimiterCeilingDb);
        Assert.Equal(1.5, options.LimiterLookaheadMs);
        Assert.Equal(80.0, options.LimiterReleaseMs);
    }

    [Fact]
    public void The_effect_drive_reference_is_the_old_pan_stage()
    {
        Assert.Equal(Math.Sqrt(0.5), new EffectDriveOptions().InputReference, 15);
    }
}
