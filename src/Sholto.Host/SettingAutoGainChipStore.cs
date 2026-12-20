using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Host;

/// <summary>Keeps the "Show auto gain on the decks" choice in the settings table ("1" or "0"). Reads before the database
/// opens; a save waits for it to open and is dropped if it never does.</summary>
public sealed class SettingAutoGainChipStore(ILibraryDatabase database, IOptions<AutoGainOptions> options) : IAutoGainChipStore
{
    private readonly ILibraryDatabase _database = database;
    private readonly bool _default = options.Value.ShowChipByDefault;

    public bool Load() => _database.PeekSetting(SettingsKeys.ShowAutoGainChip) switch { "1" => true, "0" => false, _ => _default };

    public void Save(bool show) => _ = Task.Run(async () =>
    {
        var opened = await _database.Opened;
        if (opened is null) return;
        try { await opened.Settings.SetAsync(SettingsKeys.ShowAutoGainChip, show ? "1" : "0"); }
        catch (Exception) { /* A choice that did not save is only one the next run does not remember. */ }
    });
}
