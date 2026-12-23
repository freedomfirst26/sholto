using Sholto.App.Lifecycle;

namespace Sholto.Host.Configuration;

public sealed class PeekedSetting(ILibraryDatabase database, string key) : IPeekedSetting
{
    private readonly ILibraryDatabase _database = database;
    private readonly string _key = key;

    public string? Load() => _database.PeekSetting(_key);

    public void Save(string value) => _ = Task.Run(async () =>
    {
        var opened = await _database.Opened;
        if (opened is null) return;
        try { await opened.Settings.SetAsync(_key, value); }
        catch (Exception) { /* A choice that did not save is only one the next run does not remember. */ }
    });
}
