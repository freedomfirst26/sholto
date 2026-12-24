using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="ITransitionLengths"/>. Counted from the line on each deck, in this order:
/// <list type="number">
/// <item>The incoming track's opening section ends after 4, 8, 16 or 32 bars and the outgoing track changes section on that
/// same bar: that length.</item>
/// <item>Otherwise the longest length that ends before, or with, whichever section ends first, so neither track changes in
/// the middle of the mix. With the sections of only one track known, that track decides.</item>
/// <item>No sections known on either: <see cref="TransitionOptions.FallbackLengthBars"/>, one phrase. The line is a phrase
/// line on both tracks, so one phrase later is one too.</item>
/// </list>
/// The result always ends before either track does, unless not even the shortest length fits; then it is the shortest.</summary>
public sealed class TransitionLengths(IDecks decks, IOptions<TransitionOptions> options) : ITransitionLengths
{
    // What the DJ can pick by hand (TransitionLength), shortest first.
    private readonly int[] _lengths = [4, 8, 16, 32];

    private readonly IDecks _decks = decks;
    private readonly int _fallbackBars = options.Value.FallbackLengthBars;

    public int AutoBars(TransitionPlan plan)
    {
        var from = _decks.DeckFor(plan.FromDeck);
        var to = _decks.DeckFor(plan.ToDeck);
        int room = Math.Min(from.SectionGrid.DownbeatCount - plan.FromBar, to.SectionGrid.DownbeatCount - plan.ToBar);
        int? outgoing = BarsToChange(from.Sections, plan.FromBar);
        int? incoming = BarsToChange(to.Sections, plan.ToBar);

        if (outgoing is not null && incoming is { } opening && opening <= room
            && Array.IndexOf(_lengths, opening) >= 0 && ChangesOn(from.Sections, plan.FromBar + opening))
            return opening;

        int limit = (outgoing, incoming) switch
        {
            ({ } a, { } b) => Math.Min(a, b),
            ({ } a, null) => a,
            (null, { } b) => b,
            _ => _fallbackBars,
        };
        return Longest(Math.Min(limit, room));
    }

    private int Longest(int bars)
    {
        int best = _lengths[0];
        foreach (int length in _lengths)
            if (length <= bars) best = length;
        return best;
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
