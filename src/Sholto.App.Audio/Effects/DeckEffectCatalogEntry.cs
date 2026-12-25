namespace Sholto.App.Audio.Effects;

/// <summary>One effect of the deck chain: its id (one of <see cref="Sholto.Data.Effects.DeckEffectIds"/>) and its
/// parameters, in the order of the effect's own <see cref="DeckEffect.Params"/>, the Mix row last.</summary>
public sealed record DeckEffectCatalogEntry(string EffectId, IReadOnlyList<EffectParam> Params);
