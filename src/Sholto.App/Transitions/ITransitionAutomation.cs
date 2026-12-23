namespace Sholto.App.Transitions;

/// <summary>The sound of a phrase transition. Automation only takes sound away, through stages multiplied on top
/// of the DJ's own values, and never writes those values. All calls come from the conductor on the app thread.</summary>
public interface ITransitionAutomation
{
    /// <summary>The transition window after the line, in bars; 0 when the line is the whole transition.</summary>
    int LengthBars { get; }

    /// <summary>Pre-roll starts (or the incoming deck starts late, on the line): the incoming deck goes silent.</summary>
    void Begin(TransitionPlan plan);

    /// <summary>Each frame from the pre-roll on, <paramref name="barsIn"/> bars past the line (negative before it); true
    /// when the transition is finished.</summary>
    bool Advance(TransitionPlan plan, double barsIn);

    /// <summary>The transition finished: leave the decks as the transition ends them.</summary>
    void Finish(TransitionPlan plan);

    /// <summary>The transition was cancelled or re-planned: every automation value back to neutral.</summary>
    void Abort(TransitionPlan plan);
}
