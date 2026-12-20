using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Host;

/// <summary>Keeps the cue cards' widths and collapsed state in the settings table. Reads before the database opens (as the
/// saved theme does); a save waits for it to open and is dropped if it never does.</summary>
public sealed class SettingCuePaneStore(ILibraryDatabase database) : ICuePaneStore
{
    private readonly ILibraryDatabase _database = database;

    public string? Load(string key) => _database.PeekSetting(SettingsKeys.CuePanePrefix + key);

    public void Save(string key, string value) => _ = Task.Run(async () =>
    {
        var opened = await _database.Opened;
        if (opened is null) return;
        try { await opened.Settings.SetAsync(SettingsKeys.CuePanePrefix + key, value); }
        catch (Exception) { /* A width that did not save is only a width the next run does not remember. */ }
    });
}
