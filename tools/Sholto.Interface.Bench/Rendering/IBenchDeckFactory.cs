using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Rendering;

/// <summary>Builds Bench's decks, each over the playback of an engine, and says what format they play.</summary>
public interface IBenchDeckFactory
{
    Deck CreateDeck(IDeckPlayback playback);

    BenchFormat DeckFormat { get; }
}
