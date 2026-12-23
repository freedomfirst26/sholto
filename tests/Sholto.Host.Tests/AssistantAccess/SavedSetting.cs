using Sholto.App.Browsing;
using Sholto.App.Lifecycle;
using Sholto.App.Storage.Database;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>One saved setting in memory, as both the peek before the database opens and the save after it.</summary>
internal sealed class SavedSetting(string key, string? value) : ILibraryDatabase, ISettingPreference
{
    private readonly string _key = key;
    private volatile string? _value = value;

    public string? Value => _value;

    /// <summary>What the peek says while the database cannot be read early; the saved value when null.</summary>
    public Func<string?>? Peek { get; set; }

    public Task<DatabaseStack?> Opened => Task.FromResult<DatabaseStack?>(null);

    public LibraryStack? Stores => null;

    public Task OpenAsync(Func<DatabaseStack, Task> onOpened) => Task.CompletedTask;

    public string? PeekSetting(string key) => key != _key ? null : Peek is { } peek ? peek() : _value;

    public Task<string?> GetAsync() => Task.FromResult(_value);

    public async Task SetAsync(string value)
    {
        // The earlier of two saves is the slower one: only saves that wait for each other keep the last choice.
        await Task.Delay(value == "1" ? 5 : 1);
        _value = value;
    }
}
