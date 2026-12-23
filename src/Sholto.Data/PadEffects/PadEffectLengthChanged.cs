using Sholto.Data.Effects;
using Sholto.Data.Messaging;

namespace Sholto.Data.PadEffects;

/// <summary>The pad effect BEAT ◀ ▶ steer on a deck, and its length in beats (0.25 = 1/4 beat), changed. <see cref="EffectId"/> is
/// one of <see cref="DeckEffectIds"/>.</summary>
public readonly record struct PadEffectLengthChanged(int Deck, string EffectId, double Beats) : IStateEvent
{
    public int Slot => Deck;
}
