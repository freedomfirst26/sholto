using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Decks;

/// <summary>Key lock flipped for one deck. The deck raises <see cref="DeckChange.KeyLock"/> (and so
/// <see cref="DeckKeyLockChanged"/> on the bus) only when the value changes.</summary>
public sealed class KeyLockCommandHandlers(IDecks decks) :
    ICommandHandler<ToggleKeyLock>
{
    private readonly IDecks _decks = decks;

    public void Handle(in ToggleKeyLock command) => _decks.DeckFor(command.Deck).ToggleKeyLock();
}
