using Microsoft.Extensions.Options;
using Sholto.App.Audio.BeatFx;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Effects;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Effects;

/// <summary>
/// One deck's post-mix effect chain, as an ORDERED list of factories rather
/// than hardcoded types. <see cref="Deck.AttachEngine"/> walks this in order
/// and adds each built modifier to the deck's mixer. List order is chain
/// order, because SoundFlow's own <c>SoundComponent.Process</c> iterates its
/// modifier array in the order modifiers were added.
///
/// A factory can't run before <c>AttachEngine</c> has the SoundFlow engine
/// and format — that constraint is why this is a list of delegates handed in
/// at composition (<see cref="DeckFactory"/>/<c>SholtoStackFactory</c>,
/// <c>BenchDeckFactory</c>) rather than a list of already-built modifiers.
/// </summary>
public sealed class DeckEffectFactory : IDeckEffectFactory
{
    /// <summary>Builds the chain, handing the shared <paramref name="tempoMath"/>
    /// to the tempo-synced effects that need it at their construction.</summary>
    public DeckEffectFactory(
        ITempoMath tempoMath,
        IOptions<TrimOptions> trimOptions,
        IOptions<EffectDriveOptions> driveOptions,
        IBeatFxCatalog beatFxCatalog,
        IOptions<BeatFxRackOptions> beatFxOptions)
    {
        var rackOptions = beatFxOptions.Value;
        var trim = trimOptions.Value;
        float driveReference = (float)driveOptions.Value.InputReference;
        Chain =
        [
            (engine, format) => new BiquadEq3Band(engine, format, new EffectOutputStage(format)),
            (engine, format) => new DjFilter(engine, format, new EffectOutputStage(format), driveReference),
            (engine, format) => new EchoEffect(engine, format, tempoMath, new EffectOutputStage(format)),
            (engine, format) => new BeatRepeatEffect(engine, format, tempoMath, new EffectOutputStage(format)),
            (engine, format) => new CrushEffect(engine, format, new EffectOutputStage(format), driveReference),
            (engine, format) => new TransEffect(engine, format, new EffectOutputStage(format)),
            // PAD FX1 pads 5-7: their own instances of the Beat FX Reverb, Flanger and Filter sweep (never shared with the rack).
            (engine, format) => new ReverbEffect(engine, format, tempoMath, new EffectOutputStage(format), rackOptions),
            (engine, format) => new FlangerEffect(engine, format, new EffectOutputStage(format), rackOptions),
            (engine, format) => new FilterSweepEffect(engine, format, new EffectOutputStage(format), rackOptions),
        ];
        DeckChain =
        [
            (engine, format) => new TrimEffect(engine, format, new EffectOutputStage(format), trim),
            // Chain[1] is the COLOR filter: it goes last so it colours the pad FX and the Beat FX rack as well as the dry
            // deck (a roll/echo/crush/trans or Beat FX engaged while the knob is turned still follows the knob).
            Chain[0], .. Chain.Skip(2),
            (engine, format) => BuildBeatFxRack(engine, format, tempoMath, beatFxCatalog, rackOptions),
            Chain[1],
        ];
    }

    /// <summary>The Beat FX rack with its own instance of every catalogue effect, in catalogue order. Each member has its
    /// own output stage, so it never shares state with the pad FX.</summary>
    private BeatFxRack BuildBeatFxRack(SfEngine engine, AudioFormat format, ITempoMath tempoMath, IBeatFxCatalog catalog, BeatFxRackOptions options)
    {
        var members = new List<DeckEffect>(catalog.Entries.Count);
        foreach (var entry in catalog.Entries)
        {
            members.Add(entry.Id switch
            {
                DeckEffectIds.Echo => new EchoEffect(engine, format, tempoMath, new EffectOutputStage(format)),
                DeckEffectIds.Reverb => new ReverbEffect(engine, format, tempoMath, new EffectOutputStage(format), options),
                DeckEffectIds.Flanger => new FlangerEffect(engine, format, new EffectOutputStage(format), options),
                DeckEffectIds.BeatFxFilter => new FilterSweepEffect(engine, format, new EffectOutputStage(format), options),
                _ => throw new ArgumentException($"No Beat FX effect for catalogue id '{entry.Id}'.", nameof(catalog)),
            });
        }
        return new BeatFxRack(new EffectOutputStage(format), members, catalog, format, options);
    }

    /// <summary>The effects at their fixed positions: EQ, COLOR filter, then the pad FX (echo, beat-repeat, crush, trans,
    /// reverb, flanger, filter sweep). Shared by the real app (<c>SholtoStackFactory</c>) and Sholto.Interface.Bench
    /// (<c>BenchDeckFactory</c>) so both build identical effects; a deck plays them in <see cref="DeckChain"/> order.</summary>
    public IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> Chain { get; }

    /// <summary>What a deck is built with: the TRIM gain first (ahead of the EQ), then the EQ, the pad FX (echo, roll,
    /// crush, trans, reverb, flanger, filter sweep), the Beat FX rack (<see cref="BeatFxRack"/>) and the COLOR filter LAST, so the filter stacks with both. Kept apart from <see cref="Chain"/>
    /// so the effects keep their positions there.</summary>
    public IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> DeckChain { get; }
}
