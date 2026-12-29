using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="IRideAlongProjector"/>.</summary>
public sealed class RideAlongProjector : IRideAlongProjector
{
    // A press before a phrase line never waits longer than the longest phrase and the lead bar. Only a set list's planned join can,
    // and until it is this near the deck shows the start of its track, not the emptiness before it.
    private const int LongestShownBars = 33;

    public double? Project(TransitionChanged t, int deck, double outgoingSec, DeckBarClock self, DeckBarClock outgoing)
    {
        if (t.Stage != TransitionStage.Armed || deck != t.ToDeck || t.BarsToGo > LongestShownBars) return null;
        if (!self.HasGrid || !outgoing.HasGrid) return null;
        double incomingBar = t.ToBar - (t.FromBar - outgoing.Bar(outgoingSec));
        return self.Seconds(incomingBar);
    }
}
