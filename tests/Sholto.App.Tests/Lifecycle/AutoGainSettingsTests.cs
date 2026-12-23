using Sholto.App.Settings;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>Auto gain on/off restored at startup and saved on a later choice.</summary>
public class AutoGainSettingsTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "auto-gain");

    private static string NewMusicDir() => Directory.CreateTempSubdirectory("sholto-music-").FullName;

    private static async Task Eventually(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException("The condition never became true.");
            await Task.Delay(10);
        }
    }

    private static AppLifecycleRig Rig(bool databaseAvailable = true, bool gated = false) =>
        new(databaseAvailable: databaseAvailable, gated: gated, musicDirOverride: NewMusicDir());

    [Fact]
    public void The_key_is_auto_gain() => Assert.Equal("auto_gain", SettingsKeys.AutoGain);

    [Fact]
    public async Task A_stored_off_turns_auto_gain_off()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.AutoGain, "0");

        rig.Lifecycle.Start();

        await Eventually(() => !rig.AutoGain.On);
    }

    [Fact]
    public async Task An_unreadable_value_keeps_the_default_on()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.AutoGain, "maybe");

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });

        Assert.True(rig.AutoGain.On);
    }

    [Fact]
    public async Task A_choice_is_saved()
    {
        var rig = Rig();
        rig.Lifecycle.Start();
        await rig.Database.Opened;

        await Eventually(() =>
        {
            rig.OnAppThreadAsync(() => rig.AutoGain.Handle(new SetAutoGain(false, Origin))).Wait();
            return rig.Settings.Peek(SettingsKeys.AutoGain) == "0";
        });
        await rig.OnAppThreadAsync(() => rig.AutoGain.Handle(new SetAutoGain(true, Origin)));
        await Eventually(() => rig.Settings.Peek(SettingsKeys.AutoGain) == "1");
    }

    [Fact]
    public async Task Restoring_writes_nothing()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.AutoGain, "0");

        rig.Lifecycle.Start();
        await Eventually(() => !rig.AutoGain.On);
        await Task.Delay(100);

        Assert.Equal("0", rig.Settings.Peek(SettingsKeys.AutoGain));
    }

    [Fact]
    public async Task A_choice_made_while_the_database_opens_wins_and_is_saved()
    {
        var rig = Rig(gated: true);
        await rig.Settings.SetAsync(SettingsKeys.AutoGain, "1");

        rig.Lifecycle.Start();
        await rig.OnAppThreadAsync(() => rig.AutoGain.Handle(new SetAutoGain(false, Origin)));
        rig.Database.Release();

        await Eventually(() => rig.Settings.Peek(SettingsKeys.AutoGain) == "0");
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });
        Assert.False(rig.AutoGain.On);
    }

    [Fact]
    public async Task Without_the_database_nothing_is_saved()
    {
        var rig = Rig(databaseAvailable: false);

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await rig.OnAppThreadAsync(() => rig.AutoGain.Handle(new SetAutoGain(false, Origin)));
        await Task.Delay(100);

        Assert.Null(rig.Settings.Peek(SettingsKeys.AutoGain));
    }
}
