using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Performance;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Plans where the outgoing deck leaves (its next phrase line at least
/// <see cref="TransitionOptions.MinLeadBeats"/> ahead) and which incoming bar lands there (the incoming deck's
/// phrase line at or before its cue, snapping forward when the cue is within
/// <see cref="TransitionOptions.EntrySnapBeats"/> of the next line). The rules run in a fixed order and the
/// first that fails names the refusal. A set list's join brings its own two bars and goes through the same rules; once its
/// leave bar has passed, the next phrase line takes its place.</summary>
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

    public TransitionPlanOutcome Create(int toDeck, PlannedJoin? join = null)
    {
        int fromDeck = 1 - toDeck;
        var from = _decks.DeckFor(fromDeck);
        var to = _decks.DeckFor(toDeck);

        if (!from.IsLoaded || !to.IsLoaded) return Refuse(TransitionRefusal.NotLoaded);
        if (!HasGrid(from) || !HasGrid(to)) return Refuse(TransitionRefusal.NoAnalysis);
        if (!from.IsPlaying) return Refuse(TransitionRefusal.OtherNotPlaying);
        if (to.IsPlaying) return Refuse(TransitionRefusal.AlreadyPlaying);

        int? fromBar = PlannedLine(fromDeck, join) ?? _lines.NextLine(fromDeck, _bars.Bar(fromDeck), _minLeadBeats / _bars.BeatsPerBar(fromDeck));
        if (fromBar is null) return Refuse(TransitionRefusal.NoPhrases);

        int toBar = join?.ToBar ?? _lines.LineAtOrBefore(toDeck, _bars.Bar(toDeck) + _entrySnapBeats / _bars.BeatsPerBar(toDeck))
            ?? to.PhraseGrid.PhaseBar;

        if (!to.HasSameCorrection(from) || Math.Abs(to.EffectiveBpm / from.EffectiveBpm - 1) > _tempoReachFraction)
            return Refuse(TransitionRefusal.TempoOutOfReach);

        return new TransitionPlanOutcome(new TransitionPlan(fromDeck, toDeck, fromBar.Value, toBar, join), TransitionRefusal.None);
    }

    /// <summary>The join's leave bar; null without a join, or once the deck is on that bar or past it.</summary>
    private int? PlannedLine(int deck, PlannedJoin? join) =>
        join is { } planned && _bars.Bar(deck) < planned.FromBar - _barReadToleranceBars ? planned.FromBar : null;

    private bool HasGrid(IDeckSession deck) => deck.HasAnalysis && deck.SectionGrid.BarPeriodSec > 0;

    private TransitionPlanOutcome Refuse(TransitionRefusal why) => new(null, why);
}
