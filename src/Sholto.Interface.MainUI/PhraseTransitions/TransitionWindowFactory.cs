using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionWindowFactory"/>.</summary>
public sealed class TransitionWindowFactory : ITransitionWindowFactory
{
    public WaveformTransitionWindow? Create(TransitionChanged t, TransitionShape shape, int deck, DeckBarClock clock)
    {
        if (t.Stage is not (TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running)) return null;
        if (!clock.HasGrid) return null;
        bool outgoing = deck == t.FromDeck;
        if (!outgoing && deck != t.ToDeck) return null;

        int lineBar = outgoing ? t.FromBar : t.ToBar;
        double lineSec = clock.Seconds(lineBar);
        double endSec = clock.Seconds(lineBar + Math.Max(0, t.LengthBars));
        return new WaveformTransitionWindow(t.Stage, lineSec, endSec, t.BarsToGo, t.BeatsToGo, outgoing, shape, t.LengthBars, t.FromDeck);
    }
}
