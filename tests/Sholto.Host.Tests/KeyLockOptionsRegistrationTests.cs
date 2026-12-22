using Sholto.App.Audio.TimeStretch;
using Sholto.Host.Configuration;

namespace Sholto.Host.Tests;

/// <summary>Key lock's options are registered in <see cref="SholtoOptions"/> at their defaults.</summary>
public class KeyLockOptionsRegistrationTests
{
    [Fact]
    public void Key_lock_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).KeyLock.Value;
        var fresh = new KeyLockOptions();

        Assert.Equal(fresh.WindowFrames, registered.WindowFrames);
        Assert.Equal(fresh.SearchFrames, registered.SearchFrames);
        Assert.Equal(fresh.CorrelationDecimation, registered.CorrelationDecimation);
        Assert.Equal(fresh.MinSpeed, registered.MinSpeed);
        Assert.Equal(fresh.MaxSpeed, registered.MaxSpeed);
        Assert.Equal(fresh.OnByDefault, registered.OnByDefault);
    }
}
