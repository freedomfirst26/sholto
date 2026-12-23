using Sholto.Data.Logging;
using Sholto.Data.Timing;

namespace Sholto.App.Lifecycle;

public sealed class PersistedChoice(ISettingPreference preference, IAppThread appThread, ILog log) : IPersistedChoice
{
    private readonly ISettingPreference _preference = preference;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = log;
    private readonly object _saveGate = new();
    private volatile bool _chosenThisRun;
    private Task _lastSave = Task.CompletedTask;

    public void Restore(Action<string?> apply) => _ = Task.Run(() => RestoreAsync(apply));

    public void Save(string value)
    {
        _chosenThisRun = true;
        lock (_saveGate)
        {
            var previous = _lastSave;
            _lastSave = Task.Run(() => SaveAfterAsync(previous, value));
        }
    }

    private async Task RestoreAsync(Action<string?> apply)
    {
        try
        {
            var saved = await _preference.GetAsync();
            await _appThread.InvokeAsync(() =>
            {
                // A choice made while the database was opening wins over the saved value.
                if (!_chosenThisRun) apply(saved);
            });
        }
        catch (Exception ex) { _log.Error($"restore failed: {ex.Message}"); }
    }

    private async Task SaveAfterAsync(Task previous, string value)
    {
        await previous;
        try { await _preference.SetAsync(value); }
        catch (Exception ex) { _log.Error($"persist failed: {ex.Message}"); }
    }
}
