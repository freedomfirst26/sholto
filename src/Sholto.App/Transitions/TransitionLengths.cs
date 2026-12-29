using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="ITransitionLengths"/>: reads the two decks and leaves the choice to <see cref="IAutoLength"/>.</summary>
public sealed class TransitionLengths(IDecks decks, IAutoLength auto) : ITransitionLengths
{
    private readonly IDecks _decks = decks;
    private readonly IAutoLength _auto = auto;

    public int AutoBars(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        int room = Math.Min(from.SectionGrid.DownbeatCount - plan.FromBar, to.SectionGrid.DownbeatCount - plan.ToBar);
        int? incoming = BarsToChange(to.Sections, plan.ToBar);
        return _auto.Bars(BarsToChange(from.Sections, plan.FromBar), incoming,
            incoming is { } opening && ChangesOn(from.Sections, plan.FromBar + opening), room);
    }

    /// <summary>Bars from <paramref name="bar"/> to the end of the section it is in; null when it is in none.</summary>
    private int? BarsToChange(IReadOnlyList<SongSection> sections, int bar)
    {
        for (int i = 0; i < sections.Count; i++)
            if (sections[i].StartBar <= bar && bar < sections[i].EndBar) return sections[i].EndBar - bar;
        return null;
    }

    private bool ChangesOn(IReadOnlyList<SongSection> sections, int bar)
    {
        for (int i = 0; i < sections.Count; i++)
            if (sections[i].EndBar == bar) return true;
        return false;
    }
}
