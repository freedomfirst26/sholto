using Sholto.App.Decks;
using Sholto.App.Settings;
using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IAutoGainSettings"/>. One key, <see cref="SettingsKeys.AutoGain"/>, holding "1" or "0"; an
/// absent or unreadable key keeps the default. Follows the Key lock rule (<see cref="KeyLockSettings"/>): the restore
/// waits for the database (null means no restore and no persistence), the saved value is read off the app thread and
/// applied on it with <see cref="IDeckAutoGain.Restore"/> (which is not saved back), and a choice made before the
/// database opened is held, saved once it does, and wins over the saved value.</summary>
public sealed class AutoGainSettings(ILibraryDatabase database, IDeckAutoGain autoGain, IAppThread appThread, ILogFactory logs)
    : IAutoGainSettings
{
    private const string On = "1";
    private const string Off = "0";

    private readonly ILibraryDatabase _database = database;
    private readonly IDeckAutoGain _autoGain = autoGain;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = logs.Create("AutoGain");

    // The choice arrives on the app thread and the restore runs on the thread pool, so both go through the gate.
    private readonly object _gate = new();
    private bool _persistence;
    private bool? _pending;

    public void Start()
    {
        _autoGain.Chosen += OnChosen;
        _ = Task.Run(RestoreAsync);
    }

    private async Task RestoreAsync()
    {
        try
        {
            var opened = await _database.Opened;
            if (opened is null) return;

            var saved = Parse(await opened.Settings.GetAsync(SettingsKeys.AutoGain));
            if (saved is { } on)
                await _appThread.InvokeAsync(() =>
                {
                    // A choice made while the database was opening wins over the saved value.
                    lock (_gate) { if (_pending is not null) return; }
                    _autoGain.Restore(on);
                });
        }
        catch (Exception ex) { _log.Error($"restore failed: {ex.Message}"); }
        finally { await ArmAsync(); }
    }

    // From here on a choice is saved; a choice held while the database was opening is saved now.
    private async Task ArmAsync()
    {
        var opened = await _database.Opened;
        if (opened is null) return;
        bool? held;
        lock (_gate)
        {
            _persistence = true;
            held = _pending;
            _pending = null;
        }
        if (held is { } on) Save(on);
    }

    private void OnChosen(bool on)
    {
        lock (_gate)
        {
            if (!_persistence)
            {
                _pending = on;
                return;
            }
        }
        Save(on);
    }

    private void Save(bool on)
    {
        var value = on ? On : Off;
        _ = Task.Run(async () =>
        {
            try
            {
                var opened = await _database.Opened;
                if (opened is null) return;
                await opened.Settings.SetAsync(SettingsKeys.AutoGain, value);
            }
            catch (Exception ex) { _log.Error($"persist failed: {ex.Message}"); }
        });
    }

    private bool? Parse(string? stored) => stored switch
    {
        On => true,
        Off => false,
        _ => null,
    };
}
