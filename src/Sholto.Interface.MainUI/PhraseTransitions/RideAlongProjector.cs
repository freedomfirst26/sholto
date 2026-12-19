using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="IRideAlongProjector"/>.</summary>
public sealed class RideAlongProjector : IRideAlongProjector
{
    public double? Project(TransitionChanged t, int deck, double outgoingSec, DeckBarClock self, DeckBarClock outgoing)
    {
        if (t.Stage != TransitionStage.Armed || deck != t.ToDeck) return null;
        if (!self.HasGrid || !outgoing.HasGrid) return null;
        double incomingBar = t.ToBar - (t.FromBar - outgoing.Bar(outgoingSec));
        return self.Seconds(incomingBar);
    }
}
