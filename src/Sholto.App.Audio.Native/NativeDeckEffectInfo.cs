using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Native;

/// <summary>One effect of the engine's chain, from <see cref="IDeckEffectCatalog"/>.</summary>
internal sealed class NativeDeckEffectInfo(DeckEffectCatalogEntry entry) : IDeckEffectInfo
{
    private readonly string _effectId = entry.EffectId;
    private readonly EffectParam[] _params = [.. entry.Params];

    public string EffectId => _effectId;

    public ReadOnlySpan<EffectParam> Params => _params;
}
