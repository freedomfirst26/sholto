using Sholto.App.Audio.Playback;
using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Decks;

/// <summary>The SoundFlow side of a deck, for the code that wires decks into a SoundFlow graph (the engine factory, Bench,
/// tests). In this namespace so whoever holds a <see cref="Deck"/> can reach it.</summary>
public static class SoundFlowDeckExtensions
{
    /// <summary>The playback as the SoundFlow engine sees it.</summary>
    public static IEngineDeck EngineDeck(this IDeckPlayback playback) =>
        playback as IEngineDeck ?? throw new InvalidOperationException("This deck does not play through SoundFlow.");

    public static IEngineDeck EngineDeck(this Deck deck) => deck.Playback.EngineDeck();

    /// <summary>Build the deck's own mixer and effect chain on <paramref name="engine"/>.</summary>
    public static void AttachEngine(this IDeckPlayback playback, SfEngine engine, AudioFormat format) =>
        playback.EngineDeck().AttachEngine(engine, format);

    public static void AttachEngine(this Deck deck, SfEngine engine, AudioFormat format) =>
        deck.Playback.AttachEngine(engine, format);

    /// <summary>The deck's post-effects component.</summary>
    public static SoundComponent Component(this Deck deck) => deck.EngineDeck().Component;
}
