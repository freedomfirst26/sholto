using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="IPhraseLines"/>
public sealed class PhraseLines(IDecks decks) : IPhraseLines
{
    // A bar read from a sample position carries float noise: a deck placed exactly on bar 16 can read
    // 15.9999999. Comparisons give way by this much so a whole bar counts as that bar.
    private const double BarEpsilon = 1e-6;

    private readonly IDecks _decks = decks;

    public int? NextLine(int deck, double fromBar, double minLeadBars)
    {
        var session = _decks.DeckFor(deck);
        var grid = session.SectionGrid;
        if (grid.IsEmpty) return null;
        var phrases = session.PhraseGrid;
        int earliest = Math.Max(0, (int)Math.Ceiling(fromBar + minLeadBars - BarEpsilon));
        int line = phrases.PhaseBar + CeilDiv(earliest - phrases.PhaseBar, phrases.PhraseBars) * phrases.PhraseBars;
        return line < grid.DownbeatCount ? line : null;
    }

    public int? LineAtOrBefore(int deck, double bar)
    {
        var session = _decks.DeckFor(deck);
        if (session.SectionGrid.IsEmpty) return null;
        var phrases = session.PhraseGrid;
        int latest = (int)Math.Floor(bar + BarEpsilon);
        int line = phrases.PhaseBar + FloorDiv(latest - phrases.PhaseBar, phrases.PhraseBars) * phrases.PhraseBars;
        return line >= 0 ? line : null;
    }

    private int FloorDiv(int value, int divisor) => (int)Math.Floor(value / (double)divisor);

    private int CeilDiv(int value, int divisor) => (int)Math.Ceiling(value / (double)divisor);
}
