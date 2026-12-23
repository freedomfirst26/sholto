using Sholto.App.Settings;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>Each deck's Key lock restored at startup and saved on a later choice, one key per deck.</summary>
public class KeyLockSettingsTests
{
    private static readonly string Deck1Key = SettingsKeys.KeyLockDeckPrefix + "0";
    private static readonly string Deck2Key = SettingsKeys.KeyLockDeckPrefix + "1";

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

    /// <summary>A rig whose decks start on, the deck's default.</summary>
    private static async Task<AppLifecycleRig> RigAsync(bool databaseAvailable = true, bool gated = false)
    {
        var rig = new AppLifecycleRig(databaseAvailable: databaseAvailable, gated: gated, musicDirOverride: NewMusicDir());
        await rig.OnAppThreadAsync(() =>
        {
            rig.Library.Deck1.RestoreKeyLock(true);
            rig.Library.Deck2.RestoreKeyLock(true);
        });
        return rig;
    }

    [Fact]
    public void The_keys_are_one_per_deck()
    {
        Assert.Equal("key_lock_deck:", SettingsKeys.KeyLockDeckPrefix);
    }

    [Fact]
    public async Task A_stored_off_for_deck_1_turns_deck_1_off_and_leaves_deck_2_on()
    {
        var rig = await RigAsync();
        await rig.Settings.SetAsync(Deck1Key, "0");

        rig.Lifecycle.Start();

        await Eventually(() => !rig.Library.Deck1.KeyLock);
        await rig.OnAppThreadAsync(() => { });
        Assert.True(rig.Library.Deck2.KeyLock);
    }

    [Fact]
    public async Task A_stored_on_turns_an_off_deck_on()
    {
        var rig = await RigAsync();
        await rig.OnAppThreadAsync(() => rig.Library.Deck2.RestoreKeyLock(false));
        await rig.Settings.SetAsync(Deck2Key, "1");

        rig.Lifecycle.Start();

        await Eventually(() => rig.Library.Deck2.KeyLock);
    }

    [Fact]
    public async Task An_unreadable_value_keeps_the_default()
    {
        var rig = await RigAsync();
        await rig.Settings.SetAsync(Deck1Key, "maybe");

        rig.Lifecycle.Start();

        await rig.Database.Opened;
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });
        Assert.True(rig.Library.Deck1.KeyLock);
    }

    [Fact]
    public async Task A_user_toggle_is_saved_for_its_deck()
    {
        var rig = await RigAsync();
        rig.Lifecycle.Start();
        await rig.Database.Opened;

        await Eventually(() =>
        {
            rig.OnAppThreadAsync(() => rig.Library.Deck1.SetKeyLock(false)).Wait();
            return rig.Settings.Peek(Deck1Key) == "0";
        });
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.ToggleKeyLock());
        await Eventually(() => rig.Settings.Peek(Deck1Key) == "1");

        Assert.Null(rig.Settings.Peek(Deck2Key));
    }

    [Fact]
    public async Task Restoring_writes_nothing()
    {
        var rig = await RigAsync();
        await rig.Settings.SetAsync(Deck1Key, "0");

        rig.Lifecycle.Start();
        await Eventually(() => !rig.Library.Deck1.KeyLock);
        await rig.OnAppThreadAsync(() => rig.Library.Deck2.RestoreKeyLock(false));
        await Task.Delay(100);

        Assert.Equal("0", rig.Settings.Peek(Deck1Key));
        Assert.Null(rig.Settings.Peek(Deck2Key));
    }

    [Fact]
    public async Task A_choice_made_while_the_database_opens_wins_and_is_saved()
    {
        var rig = await RigAsync(gated: true);
        await rig.Settings.SetAsync(Deck1Key, "0");

        rig.Lifecycle.Start();
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.SetKeyLock(true));
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.SetKeyLock(false));
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.SetKeyLock(true));
        rig.Database.Release();

        await Eventually(() => rig.Settings.Peek(Deck1Key) == "1");
        await Task.Delay(100);
        await rig.OnAppThreadAsync(() => { });
        Assert.True(rig.Library.Deck1.KeyLock);
    }

    [Fact]
    public async Task Without_the_database_nothing_is_restored_or_saved()
    {
        var rig = await RigAsync(databaseAvailable: false);

        rig.Lifecycle.Start();
        await rig.Database.Opened;
        await rig.OnAppThreadAsync(() => rig.Library.Deck1.ToggleKeyLock());
        await Task.Delay(100);

        Assert.False(rig.Library.Deck1.KeyLock);
        Assert.Null(rig.Settings.Peek(Deck1Key));
    }
}
