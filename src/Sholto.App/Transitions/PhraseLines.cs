using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IPhraseLines"/>
public sealed class PhraseLines(IDecks decks, IOptions<TransitionOptions> options) : IPhraseLines
{
    private readonly IDecks _decks = decks;

    // Comparisons give way by this much, so a deck placed exactly on a bar counts as on that bar.
    private readonly double _barReadToleranceBars = options.Value.BarReadToleranceBars;

    public int? NextLine(int deck, double fromBar, double minLeadBars)
    {
        var session = _decks.DeckFor(deck);
        var grid = session.SectionGrid;
        if (grid.IsEmpty) return null;
        var phrases = session.PhraseGrid;
        int earliest = Math.Max(0, (int)Math.Ceiling(fromBar + minLeadBars - _barReadToleranceBars));
        int line = phrases.PhaseBar + CeilDiv(earliest - phrases.PhaseBar, phrases.PhraseBars) * phrases.PhraseBars;
        return line < grid.DownbeatCount ? line : null;
    }

    public int? LineAtOrBefore(int deck, double bar)
    {
        var session = _decks.DeckFor(deck);
        if (session.SectionGrid.IsEmpty) return null;
        var phrases = session.PhraseGrid;
        int latest = (int)Math.Floor(bar + _barReadToleranceBars);
        int line = phrases.PhaseBar + FloorDiv(latest - phrases.PhaseBar, phrases.PhraseBars) * phrases.PhraseBars;
        return line >= 0 ? line : null;
    }

    private int FloorDiv(int value, int divisor) => (int)Math.Floor(value / (double)divisor);

    private int CeilDiv(int value, int divisor) => (int)Math.Ceiling(value / (double)divisor);
}
