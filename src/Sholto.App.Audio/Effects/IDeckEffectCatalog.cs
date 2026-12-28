namespace Sholto.App.Audio.Effects;

/// <summary>The effect and parameter table of a deck's chain, available without building any effect.</summary>
public interface IDeckEffectCatalog
{
    /// <summary>Every effect of a deck's chain, in chain order.</summary>
    IReadOnlyList<DeckEffectCatalogEntry> Entries { get; }
}
