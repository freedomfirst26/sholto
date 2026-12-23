using Sholto.Data.Effects;
using Sholto.Data.Messaging;

namespace Sholto.Data.PadEffects;

/// <summary>A held PAD FX1 effect (Reverb, Flanger or Filter sweep, see <see cref="DeckEffectIds"/>) was engaged or released on a deck.</summary>
public readonly record struct PadEffectChanged(int Deck, string EffectId, bool On) : IStateEvent
{
    private const int PadEffectCount = 3;

    /// <summary>One slot per deck and effect, so each keeps its own replayed value.</summary>
    public int Slot => Deck * PadEffectCount + EffectId switch
    {
        DeckEffectIds.Flanger => 1,
        DeckEffectIds.FilterSweep => 2,
        _ => 0,
    };
}
