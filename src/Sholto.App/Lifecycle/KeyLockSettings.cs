using Sholto.App.Decks;
using Sholto.App.Settings;
using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IKeyLockSettings"/>. One key per deck, <see cref="SettingsKeys.KeyLockDeckPrefix"/> plus
/// the deck index, holding "1" or "0"; an absent or unreadable key keeps the deck's default. Follows the backspin
/// rule in <see cref="SettingsRestorer"/>: the restore waits for the database (null means no restore and no
/// persistence), the saved values are read off the app thread and applied on it with
/// <see cref="IDeckSession.RestoreKeyLock"/> (which is not saved back), and a choice made before the database
/// opened is held, saved once it does, and wins over the saved value.</summary>
public sealed class KeyLockSettings(ILibraryDatabase database, IDecks decks, IAppThread appThread, ILogFactory logs)
    : IKeyLockSettings
{
    private const int DeckCount = 2;
    private const string On = "1";
    private const string Off = "0";

    private readonly ILibraryDatabase _database = database;
    private readonly IDecks _decks = decks;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = logs.Create("KeyLock");

    // The choice arrives on the app thread and the restore runs on the thread pool, so both go through the gate.
    private readonly object _gate = new();
    private bool _persistence;
    private readonly bool?[] _pending = new bool?[DeckCount];

    public void Start()
    {
        for (int deck = 0; deck < DeckCount; deck++)
        {
            int index = deck;
            _decks.DeckFor(index).KeyLockChosen += on => OnChosen(index, on);
        }
        _ = Task.Run(RestoreAsync);
    }

    private async Task RestoreAsync()
    {
        try
        {
            var opened = await _database.Opened;
            if (opened is null) return;

            var saved = new bool?[DeckCount];
            for (int deck = 0; deck < DeckCount; deck++)
                saved[deck] = Parse(await opened.Settings.GetAsync(Key(deck)));

            await _appThread.InvokeAsync(() =>
            {
                for (int deck = 0; deck < DeckCount; deck++)
                {
                    if (saved[deck] is not { } on) continue;
                    // A choice made while the database was opening wins over the saved value.
                    lock (_gate) { if (_pending[deck] is not null) continue; }
                    _decks.DeckFor(deck).RestoreKeyLock(on);
                }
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
        var held = new bool?[DeckCount];
        lock (_gate)
        {
            _persistence = true;
            for (int deck = 0; deck < DeckCount; deck++)
            {
                held[deck] = _pending[deck];
                _pending[deck] = null;
            }
        }
        for (int deck = 0; deck < DeckCount; deck++)
            if (held[deck] is { } on) Save(deck, on);
    }

    private void OnChosen(int deck, bool on)
    {
        lock (_gate)
        {
            if (!_persistence)
            {
                _pending[deck] = on;
                return;
            }
        }
        Save(deck, on);
    }

    private void Save(int deck, bool on)
    {
        var key = Key(deck);
        var value = on ? On : Off;
        _ = Task.Run(async () =>
        {
            try
            {
                var opened = await _database.Opened;
                if (opened is null) return;
                await opened.Settings.SetAsync(key, value);
            }
            catch (Exception ex) { _log.Error($"persist failed: {ex.Message}"); }
        });
    }

    private string Key(int deck) =>
        SettingsKeys.KeyLockDeckPrefix + deck.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private bool? Parse(string? stored) => stored switch
    {
        On => true,
        Off => false,
        _ => null,
    };
}
