using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Host.Configuration;

/// <summary>Keeps the search column widths in the settings table. Reads before the database opens (as the saved theme
/// does); a save waits for it to open and is dropped if it never does.</summary>
public sealed class SettingSearchColumnStore(IPeekedSetting setting) : ISearchColumnStore
{
    private readonly IPeekedSetting _setting = setting;

    public string? Load() => _setting.Load();

    public void Save(string value) => _setting.Save(value);
}
