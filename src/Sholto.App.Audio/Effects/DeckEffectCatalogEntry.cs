namespace Sholto.App.Audio.Effects;

/// <summary>One effect of the deck chain: its id (one of <see cref="Sholto.Data.Effects.DeckEffectIds"/>) and its
/// parameters, the Mix row last.</summary>
public sealed record DeckEffectCatalogEntry(string EffectId, IReadOnlyList<EffectParam> Params);
