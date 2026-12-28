using Sholto.Data.Effects;

namespace Sholto.App.Audio.Effects;

/// <summary>
/// The same table the effects of <see cref="DeckEffectFactory.DeckChain"/> carry in <see cref="DeckEffect.Params"/>,
/// written out so that a caller needs no SoundFlow engine, format or effect object to read it. None of these ids, ranges
/// or defaults depends on an options class: options change how an effect sounds, not its parameter rows.
///
/// DeckEffectCatalogTests builds the real chain and fails when this table differs from it, and when
/// tests/golden-corpus/effect-catalog.json differs from this table. Change an effect's rows, this table and that file
/// together.
/// </summary>
public sealed class DeckEffectCatalog : IDeckEffectCatalog
{
    /// <inheritdoc/>
    public IReadOnlyList<DeckEffectCatalogEntry> Entries { get; }

    public DeckEffectCatalog()
    {
        Entries =
        [
            Entry(DeckEffectIds.Trim,
                new(TrimEffect.PositionParamId, "Position", 0.0, 1.0, TrimEffect.DefaultPosition, EffectParamCurve.Linear),
                new(TrimEffect.AutoGainParamId, "AutoGain", -TrimEffect.AutoGainLimitDb, TrimEffect.AutoGainLimitDb, 0.0,
                    EffectParamCurve.Linear)),
            Entry(DeckEffectIds.Eq,
                new(0, "Low", 0.0, 2.0, 1.0, EffectParamCurve.Linear),
                new(1, "Mid", 0.0, 2.0, 1.0, EffectParamCurve.Linear),
                new(2, "High", 0.0, 2.0, 1.0, EffectParamCurve.Linear)),
            BeatSynced(DeckEffectIds.Echo, 0.125, 4.0, 0.5),
            BeatSynced(DeckEffectIds.Roll, 0.0625, 4.0, 0.25),
            Entry(DeckEffectIds.Crush,
                new(0, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
                new(1, "Amount", 0.0, 1.0, CrushEffect.DefaultAmount, EffectParamCurve.Linear)),
            Entry(DeckEffectIds.Trans,
                new(TransEffect.EnabledParamId, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
                new(TransEffect.BeatsParamId, "Beats", 1.0 / 16.0, 1.0, 0.25, EffectParamCurve.Linear)),
            BeatSynced(DeckEffectIds.Reverb, 1.0, 16.0, 4.0),
            BeatSynced(DeckEffectIds.Flanger, 1.0, 32.0, 16.0),
            BeatSynced(DeckEffectIds.FilterSweep, 1.0, 32.0, 8.0),
            Entry(DeckEffectIds.ColorFilter,
                new EffectParam(0, "Position", 0.0, 1.0, 0.5, EffectParamCurve.Linear)),
        ];
    }

    /// <summary>One effect's entry: its own rows, then the Mix row every effect ends with.</summary>
    private DeckEffectCatalogEntry Entry(string effectId, params EffectParam[] ownParams) =>
        new(effectId, [.. ownParams, new(DeckEffect.MixParamId, "Mix", 0.0, 1.0, 1.0, EffectParamCurve.Linear)]);

    /// <summary>The entry of a <see cref="BeatSyncedEffect"/>: the switch and the length in beats.</summary>
    private DeckEffectCatalogEntry BeatSynced(string effectId, double minBeats, double maxBeats, double defaultBeats) =>
        Entry(effectId,
            new(BeatSyncedEffect.EnabledParamId, "Enabled", 0.0, 1.0, 0.0, EffectParamCurve.Boolean),
            new(BeatSyncedEffect.BeatsParamId, "Beats", minBeats, maxBeats, defaultBeats, EffectParamCurve.Linear));
}
