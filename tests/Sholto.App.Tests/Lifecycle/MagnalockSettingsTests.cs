using Sholto.App.Settings;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>Magnalock on/off restored at startup and saved on a later choice.</summary>
public class MagnalockSettingsTests
{
    private static readonly Origin Origin = new(InterfaceIds.Bench, "test", "magnalock");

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
    public void The_key_is_magnalock() => Assert.Equal("magnalock", SettingsKeys.Magnalock);

    [Fact]
    public async Task A_stored_off_turns_Magnalock_off()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.Magnalock, "0");

        rig.Lifecycle.Start();

        await Eventually(() => !rig.Magnalock.On);
    }

    [Fact]
    public async Task An_unreadable_value_keeps_the_default_on()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.Magnalock, "maybe");

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });

        Assert.True(rig.Magnalock.On);
    }

    [Fact]
    public async Task A_choice_is_saved_and_comes_back_after_a_restart()
    {
        var first = Rig();
        first.Lifecycle.Start();
        await first.Database.Opened;
        await first.OnAppThreadAsync(() => first.Magnalock.Handle(new ToggleMagnalock(Origin)));
        await Eventually(() => first.Settings.Peek(SettingsKeys.Magnalock) == "0");

        var second = Rig();
        await second.Settings.SetAsync(SettingsKeys.Magnalock, first.Settings.Peek(SettingsKeys.Magnalock)!);
        Assert.True(second.Magnalock.On);
        second.Lifecycle.Start();
        await Eventually(() => !second.Magnalock.On);

        await second.OnAppThreadAsync(() => second.Magnalock.Handle(new ToggleMagnalock(Origin)));
        await Eventually(() => second.Settings.Peek(SettingsKeys.Magnalock) == "1");
    }

    [Fact]
    public async Task Restoring_writes_nothing()
    {
        var rig = Rig();
        await rig.Settings.SetAsync(SettingsKeys.Magnalock, "0");

        rig.Lifecycle.Start();
        await Eventually(() => !rig.Magnalock.On);
        await Task.Delay(100);

        Assert.Equal("0", rig.Settings.Peek(SettingsKeys.Magnalock));
    }

    [Fact]
    public async Task A_choice_made_while_the_database_opens_wins_and_is_saved()
    {
        var rig = Rig(gated: true);
        await rig.Settings.SetAsync(SettingsKeys.Magnalock, "1");

        rig.Lifecycle.Start();
        await rig.OnAppThreadAsync(() => rig.Magnalock.Handle(new ToggleMagnalock(Origin)));
        rig.Database.Release();

        await Eventually(() => rig.Settings.Peek(SettingsKeys.Magnalock) == "0");
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });
        Assert.False(rig.Magnalock.On);
    }

    [Fact]
    public async Task Without_the_database_nothing_is_saved()
    {
        var rig = Rig(databaseAvailable: false);

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await rig.OnAppThreadAsync(() => rig.Magnalock.Handle(new ToggleMagnalock(Origin)));
        await Task.Delay(100);

        Assert.Null(rig.Settings.Peek(SettingsKeys.Magnalock));
    }
}
