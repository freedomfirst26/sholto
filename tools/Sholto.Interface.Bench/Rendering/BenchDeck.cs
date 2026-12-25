using Sholto.App.Audio.Decks;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// Builds a real <see cref="Deck"/> wired with the no-op fakes from
/// <see cref="NoOpAudioFileDecoder"/> and attached to a shared offline engine — the same
/// object the live app plays through, just never connected to a sound card.
/// </summary>
public sealed class BenchDeck : IBenchDeck
{
    private readonly IBenchEngineFactory _engines;

    /// <summary>Over the C# engine.</summary>
    /// <param name="deckFactory">Builds each deck and supplies the format it is attached with.</param>
    public BenchDeck(IBenchDeckFactory deckFactory) => _engines = new ManagedBenchEngineFactory(deckFactory);

    /// <summary>Over the engine <paramref name="engines"/> builds.</summary>
    public BenchDeck(IBenchEngineFactory engines) => _engines = engines;

    /// <summary>A fresh offline engine; it opens no playback device.</summary>
    public IBenchEngine CreateEngine() => _engines.Create();

    public Deck Create(IBenchEngine engine)
    {
        var deck = engine.CreateDeck();
        engine.Attach(deck);
        return deck;
    }

    /// <summary>Attaches, loads and starts playback of <paramref name="filePath"/>
    /// at the given master-path gain (see <see cref="Deck.Volume"/> — it writes
    /// <see cref="Deck.MasterGain"/> directly).</summary>
    public Deck LoadAndPlay(IBenchEngine engine, string filePath, float gain)
    {
        var deck = Create(engine);
        deck.Volume = gain;
        deck.LoadStreaming(filePath);
        deck.Play();
        return deck;
    }
}
