using Sholto.App.Decks;
using Sholto.App.Settings;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IKeyLockSettings"/>. One switch per deck, <see cref="SettingsKeys.KeyLockDeckPrefix"/> plus
/// the deck index; an absent or unreadable value keeps the deck's default. A saved value is applied with
/// <see cref="IDeckSession.RestoreKeyLock"/>, which is not saved back.</summary>
public sealed class KeyLockSettings(IDecks decks, IReadOnlyList<IPersistedSwitch> switches) : IKeyLockSettings
{
    private readonly IDecks _decks = decks;
    private readonly IReadOnlyList<IPersistedSwitch> _switches = switches;

    public void Start()
    {
        for (int deck = 0; deck < _switches.Count; deck++)
        {
            var session = _decks.DeckFor(deck);
            var saved = _switches[deck];
            session.KeyLockChosen += saved.Save;
            saved.Restore(session.RestoreKeyLock);
        }
    }
}
