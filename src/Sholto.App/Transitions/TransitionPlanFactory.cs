using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Plans where the outgoing deck leaves (its next phrase line at least
/// <see cref="TransitionOptions.MinLeadBeats"/> ahead) and which incoming bar lands there (the incoming deck's
/// phrase line at or before its cue, snapping forward when the cue is within
/// <see cref="TransitionOptions.EntrySnapBeats"/> of the next line). The rules run in a fixed order and the
/// first that fails names the refusal. A planned join brings its own two bars and goes through the same rules in the
/// same order.</summary>
public sealed class TransitionPlanFactory : ITransitionPlanFactory
{
    private readonly IDecks _decks;
    private readonly IDeckBars _bars;
    private readonly IPhraseLines _lines;
    private readonly double _minLeadBeats;
    private readonly double _entrySnapBeats;
    private readonly double _tempoReachFraction;
    private readonly double _barReadToleranceBars;

    public TransitionPlanFactory(IDecks decks, IDeckBars bars, IPhraseLines lines, IOptions<TransitionOptions> options)
    {
        _decks = decks;
        _bars = bars;
        _lines = lines;
        var o = options.Value;
        _minLeadBeats = o.MinLeadBeats;
        _entrySnapBeats = o.EntrySnapBeats;
        _tempoReachFraction = o.TempoReachFraction;
        _barReadToleranceBars = o.BarReadToleranceBars;
    }

    public TransitionPlanOutcome Create(int toDeck) => Create(toDeck, null);

    public TransitionPlanOutcome Create(int toDeck, PlannedJoin join) => Create(toDeck, (PlannedJoin?)join);

    private TransitionPlanOutcome Create(int toDeck, PlannedJoin? join)
    {
        int fromDeck = 1 - toDeck;
        var from = _decks.DeckFor(fromDeck);
        var to = _decks.DeckFor(toDeck);

        if (!from.IsLoaded || !to.IsLoaded) return Refuse(TransitionRefusal.NotLoaded);
        if (!HasGrid(from) || !HasGrid(to)) return Refuse(TransitionRefusal.NoAnalysis);
        if (!from.IsPlaying) return Refuse(TransitionRefusal.OtherNotPlaying);
        if (to.IsPlaying) return Refuse(TransitionRefusal.AlreadyPlaying);

        int? fromBar = join is { } leaving ? PlannedLine(fromDeck, leaving) : NextPhraseLine(fromDeck);
        if (fromBar is null) return Refuse(join is null ? TransitionRefusal.NoPhrases : TransitionRefusal.LinePassed);

        int toBar = join?.ToBar ?? EntryPhraseLine(toDeck);

        if (Math.Abs(to.EffectiveBpm / from.EffectiveBpm - 1) > _tempoReachFraction)
            return Refuse(TransitionRefusal.TempoOutOfReach);

        return new TransitionPlanOutcome(new TransitionPlan(fromDeck, toDeck, fromBar.Value, toBar, join), TransitionRefusal.None);
    }

    private int? NextPhraseLine(int deck) => _lines.NextLine(deck, _bars.Bar(deck), _minLeadBeats / _bars.BeatsPerBar(deck));

    private int EntryPhraseLine(int deck) =>
        _lines.LineAtOrBefore(deck, _bars.Bar(deck) + _entrySnapBeats / _bars.BeatsPerBar(deck))
            ?? _decks.DeckFor(deck).PhraseGrid.PhaseBar;

    /// <summary>The join's leave bar, or null once the deck is on it or past it.</summary>
    private int? PlannedLine(int deck, PlannedJoin join) =>
        _bars.Bar(deck) < join.FromBar - _barReadToleranceBars ? join.FromBar : null;

    private bool HasGrid(IDeckSession deck) => deck.HasAnalysis && deck.SectionGrid.BarPeriodSec > 0;

    private TransitionPlanOutcome Refuse(TransitionRefusal why) => new(null, why);
}
