using Sholto.App.Audio.BeatFx;
using Sholto.App.BeatFx;
using Sholto.Host.Configuration;

namespace Sholto.Host.Tests;

/// <summary>The Beat FX unit's and rack's options are registered in <see cref="SholtoOptions"/> at their defaults.</summary>
public class BeatFxOptionsRegistrationTests
{
    [Fact]
    public void Beat_fx_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).BeatFx.Value;
        var fresh = new BeatFxOptions();

        Assert.Equal(fresh.DefaultEffectId, registered.DefaultEffectId);
        Assert.Equal(fresh.DefaultLevel, registered.DefaultLevel);
        Assert.Equal(fresh.LevelStep, registered.LevelStep);
        Assert.Equal(fresh.DefaultChannel, registered.DefaultChannel);
    }

    [Fact]
    public void Beat_fx_rack_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).BeatFxRack.Value;
        var fresh = new BeatFxRackOptions();

        Assert.Equal(fresh.TailSeconds, registered.TailSeconds);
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
