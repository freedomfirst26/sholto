using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IDeckBars"/>
public sealed class DeckBars(IDecks decks) : IDeckBars
{
    private readonly IDecks _decks = decks;

    public double Bar(int deck)
    {
        var session = _decks.DeckFor(deck);
        var bars = session.SectionGrid.Bars;
        return bars.HasGrid ? bars.BarAt(session.PlaybackSeconds) : 0.0;
    }

    public double Seconds(int deck, double bar) => _decks.DeckFor(deck).SectionGrid.Bars.SecondsAt(bar);

    public int BeatsPerBar(int deck) => _decks.DeckFor(deck).SectionGrid.BeatsPerBar;
}
