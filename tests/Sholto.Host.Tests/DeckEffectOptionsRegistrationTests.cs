using Sholto.App.Audio.Effects;
using Sholto.Host.Configuration;


namespace Sholto.Host.Tests;

public class DeckEffectOptionsRegistrationTests
{
    [Fact]
    public void Trim_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).Trim.Value;

        Assert.Equal(new TrimOptions().MaxDb, registered.MaxDb);
    }

    [Fact]
    public void Effect_drive_options_are_registered_with_their_defaults()
    {
        var registered = new SholtoOptions(new RecordingLogFactory(), new Sholto.Interface.MainUI.Configuration.FeatureOptions()).EffectDrive.Value;

        Assert.Equal(new EffectDriveOptions().InputReference, registered.InputReference);
    }
}
