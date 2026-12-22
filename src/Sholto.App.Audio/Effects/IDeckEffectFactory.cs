using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Effects;

/// <summary>The per-deck effect chain.</summary>
public interface IDeckEffectFactory
{
    IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> Chain { get; }

    /// <summary>The chain a deck is built with: TRIM, the EQ, the pad FX, the Beat FX rack, then the COLOR filter last.</summary>
    IReadOnlyList<Func<SfEngine, AudioFormat, SoundModifier>> DeckChain { get; }
}
