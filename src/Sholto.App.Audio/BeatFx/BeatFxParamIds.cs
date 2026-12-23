using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;

namespace Sholto.App.Audio.BeatFx;

/// <summary>Parameter ids of the per-deck <c>beatfx</c> rack, for <see cref="DeckEffect.SetParam"/>. Protocol facts, so
/// consts.</summary>
public sealed class BeatFxParamIds
{
    /// <summary>The rack's <see cref="DeckEffect.EffectId"/>.</summary>
    public const string EffectId = DeckEffectIds.BeatFxRack;

    /// <summary>On (non-zero) or off (0).</summary>
    public const int Enabled = 0;

    /// <summary>The selected catalogue index.</summary>
    public const int Select = 1;

    /// <summary>Beats of catalogue entry i live at row <c>BeatsBase + i</c>.</summary>
    public const int BeatsBase = 10;
}
