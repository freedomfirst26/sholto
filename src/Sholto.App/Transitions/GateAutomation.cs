using Sholto.App.Decks;

namespace Sholto.App.Transitions;

/// <summary>Phase 1's sound: the incoming deck is silent through the pre-roll and opens fully on the line. The
/// outgoing deck is never touched.</summary>
public sealed class GateAutomation(IDecks decks) : ITransitionAutomation
{
    private const double Silent = 0.0;
    private const double Open = 1.0;

    private readonly IDecks _decks = decks;

    public int LengthBars(TransitionPlan plan) => 0;

    public void Begin(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Silent;

    public bool Advance(TransitionPlan plan, double barsIn)
    {
        _decks.DeckFor(plan.ToDeck).AutomationGain = Open;
        return true;
    }

    public void Finish(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Open;

    public void Abort(TransitionPlan plan) => _decks.DeckFor(plan.ToDeck).AutomationGain = Open;
}
