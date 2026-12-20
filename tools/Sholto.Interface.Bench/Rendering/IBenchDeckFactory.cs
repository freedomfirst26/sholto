using Sholto.App.Audio;
using Sholto.App.Audio.BeatFx;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// What <see cref="BenchDeck"/>, <see cref="DeckAdvance"/> and
/// <see cref="Sholto.Interface.Bench.Headless.CapturingDeckFactory"/> take from Bench's deck factory: the
/// <see cref="IDeckFactory"/> port plus the concrete <see cref="Deck"/> (Bench is a
/// composition root and needs internals and <c>AttachEngine</c>) and the format
/// every Bench deck is attached with.
/// </summary>
public interface IBenchDeckFactory : IDeckFactory
{
    /// <summary>The format every Bench deck is attached with.</summary>
    AudioFormat DeckFormat { get; }

    /// <summary>The Beat FX catalogue every deck's rack is built from; the headless host hands the same one to the
    /// App's Beat FX unit, so FX SELECT indexes the list the racks hold.</summary>
    IBeatFxCatalog BeatFxCatalog { get; }

    /// <summary>The concrete Deck, not wrapped in its ports.</summary>
    Deck CreateDeck();
}
