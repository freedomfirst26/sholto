using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <summary>Phase 1's sound: the incoming deck is silent through the pre-roll and opens fully on the line. The
/// outgoing deck is never touched. A planned join then holds its window open for the DJ to mix in; a phrase queue has
/// no window.</summary>
public sealed class GateAutomation(IDecks decks) : ITransitionAutomation
{
    private const double Silent = 0.0;
    private const double Open = 1.0;

    private readonly IDecks _decks = decks;

    public int LengthBars(TransitionPlan plan) => plan.Join?.LengthBars ?? 0;

    public void Begin(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Silent;

    public bool Advance(TransitionPlan plan, double barsIn)
    {
        _decks.DeckFor(plan.ToDeck).AutomationGain = Open;
        int length = LengthBars(plan);
        // The line may be read a hair early, so without a window it is over at once, not at bar 0 exactly.
        return length == 0 || barsIn >= length;
    }

    public void Finish(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Open;

    public void Abort(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Open;
}
