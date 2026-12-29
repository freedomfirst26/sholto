using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Decks;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>
/// Builds a real <see cref="Deck"/> with no analysis behind it, attached to a shared offline engine — the same
/// object the live app plays through, just never connected to a sound card.
/// </summary>
public sealed class BenchDeck(IBenchEngineFactory engines, IAudioFileDecoder decoder) : IBenchDeck
{
    private readonly IBenchEngineFactory _engines = engines;
    private readonly IAudioFileDecoder _decoder = decoder;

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
        deck.Load(filePath, _decoder.Decode(filePath), AudioFileDecoder.TargetSampleRate);
        deck.Play();
        return deck;
    }
}
