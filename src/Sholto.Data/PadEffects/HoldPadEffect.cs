using Sholto.Data.Effects;
using Sholto.Data.Messaging;

namespace Sholto.Data.PadEffects;

/// <summary>A held PAD FX1 effect on a deck (Reverb, Flanger or Filter sweep, named by <see cref="EffectId"/>, one of
/// <see cref="DeckEffectIds"/>): on while <see cref="Pressed"/>, off when it goes false.</summary>
public readonly record struct HoldPadEffect(int Deck, string EffectId, bool Pressed, Origin Origin) : IHoldCommand
{
    public bool IsRelease => !Pressed;
}
