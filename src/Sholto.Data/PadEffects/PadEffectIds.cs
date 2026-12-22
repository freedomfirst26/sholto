using Sholto.Data.BeatFx;

namespace Sholto.Data.PadEffects;

/// <summary>The ids of the held PAD FX1 effects driven by <see cref="HoldPadEffect"/> (PAD FX1 pads 5 to 7), the same ids the
/// effects carry in the deck's chain and in <see cref="BeatFxLengthChanged"/>.</summary>
public static class PadEffectIds
{
    public const string Reverb = "reverb";
    public const string Flanger = "flanger";
    public const string FilterSweep = "filtersweep";

    public const int Count = 3;
}
