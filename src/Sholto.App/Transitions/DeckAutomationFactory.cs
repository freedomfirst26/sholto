using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IDeckAutomationFactory"/>
public sealed class DeckAutomationFactory(IDecks decks) : IDeckAutomationFactory
{
    private readonly IDecks _decks = decks;

    public IDeckAutomation Create(int deck) => new DeckAutomation(_decks.DeckFor(deck));
}
