using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Host.Configuration;

/// <summary>Keeps the "Show auto gain on the decks" choice in the settings table ("1" or "0"). Reads before the database
/// opens; a save waits for it to open and is dropped if it never does.</summary>
public sealed class SettingAutoGainChipStore(IPeekedSetting setting, IOptions<AutoGainOptions> options) : IAutoGainChipStore
{
    private const string Shown = "1";
    private const string Hidden = "0";

    private readonly IPeekedSetting _setting = setting;
    private readonly bool _default = options.Value.ShowChipByDefault;

    public bool Load() => _setting.Load() switch { Shown => true, Hidden => false, _ => _default };

    public void Save(bool show) => _setting.Save(show ? Shown : Hidden);
}
