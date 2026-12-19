using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IDeckBars"/>
public sealed class DeckBars(IDecks decks) : IDeckBars
{
    private readonly IDecks _decks = decks;

    public double Bar(int deck)
    {
        var session = _decks.DeckFor(deck);
        var grid = session.SectionGrid;
        double period = grid.BarPeriodSec;
        return period > 0 ? (session.PlaybackSeconds - grid.FirstDownbeatSec) / period : 0.0;
    }

    public double Seconds(int deck, double bar)
    {
        var grid = _decks.DeckFor(deck).SectionGrid;
        return grid.FirstDownbeatSec + bar * grid.BarPeriodSec;
    }

    public int BeatsPerBar(int deck) => _decks.DeckFor(deck).SectionGrid.BeatsPerBar;
}
