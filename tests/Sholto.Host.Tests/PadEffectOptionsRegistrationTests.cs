using Sholto.App.Audio.Effects;
using Sholto.Host.Configuration;

namespace Sholto.Host.Tests;

/// <summary>The pad effects' options are registered in <see cref="SholtoOptions"/> at their defaults.</summary>
public class PadEffectOptionsRegistrationTests
{
    [Fact]
    public void Pad_effect_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).PadEffect.Value;
        var fresh = new PadEffectOptions();

        Assert.Equal(fresh.ReverbMinSeconds, registered.ReverbMinSeconds);
        Assert.Equal(fresh.ReverbMaxSeconds, registered.ReverbMaxSeconds);
        Assert.Equal(fresh.ReverbDamping, registered.ReverbDamping);
        Assert.Equal(fresh.ReverbWetGain, registered.ReverbWetGain);
        Assert.Equal(fresh.ReverbInputGain, registered.ReverbInputGain);
        Assert.Equal(fresh.FlangerMinDelayMs, registered.FlangerMinDelayMs);
        Assert.Equal(fresh.FlangerMaxDelayMs, registered.FlangerMaxDelayMs);
        Assert.Equal(fresh.FlangerFeedback, registered.FlangerFeedback);
        Assert.Equal(fresh.FilterResonance, registered.FilterResonance);
        Assert.Equal(fresh.FilterMinHz, registered.FilterMinHz);
        Assert.Equal(fresh.FilterMaxHz, registered.FilterMaxHz);
    }
}
