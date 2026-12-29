using Sholto.App.Settings;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>Settings held in memory. A test can hold a write back, to have a later one overtake it.</summary>
internal sealed class FakeSettingsStore : ISettingsStore
{
    private readonly Dictionary<string, string> _values = [];
    private readonly Dictionary<string, int> _writes = [];
    private readonly Dictionary<string, TaskCompletionSource> _held = [];

    public Task<string?> GetAsync(string key) =>
        Task.FromResult(_values.TryGetValue(key, out var value) ? value : null);

    public async Task SetAsync(string key, string value)
    {
        TaskCompletionSource? held;
        lock (_values) _held.Remove(key, out held);
        if (held is not null) await held.Task;
        lock (_values)
        {
            _values[key] = value;
            _writes[key] = _writes.GetValueOrDefault(key) + 1;
        }
    }

    /// <summary>The next write of <paramref name="key"/> does not land until the returned source is completed.</summary>
    public TaskCompletionSource HoldNextWrite(string key)
    {
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_values) _held[key] = held;
        return held;
    }

    /// <summary>How many writes of <paramref name="key"/> have landed.</summary>
    public int WritesOf(string key)
    {
        lock (_values) return _writes.GetValueOrDefault(key);
    }

    /// <summary>The stored value, or null.</summary>
    public string? Peek(string key)
    {
        lock (_values) return _values.TryGetValue(key, out var value) ? value : null;
    }
}
