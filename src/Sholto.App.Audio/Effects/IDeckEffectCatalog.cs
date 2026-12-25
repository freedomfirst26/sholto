namespace Sholto.App.Audio.Effects;

/// <summary>The effect and parameter table of a deck's chain, available without building any effect.</summary>
public interface IDeckEffectCatalog
{
    /// <summary>Every effect of a deck's chain, in the order of <see cref="IDeckEffectFactory.DeckChain"/>.</summary>
    IReadOnlyList<DeckEffectCatalogEntry> Entries { get; }
}
