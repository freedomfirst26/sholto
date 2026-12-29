using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;

namespace Sholto.Interface.Bench.Engines;

/// <summary>One offline sound engine and its decks: No playback device is opened.</summary>
public interface IBenchEngine : IDisposable
{
    /// <summary>A deck of this engine, not yet attached.</summary>
    Deck CreateDeck();

    /// <summary>Attaches a deck of this engine: its effect chain exists from here on.</summary>
    void Attach(Deck deck);

    /// <summary>The engine's bus, which mixes every one of its decks.</summary>
    IBenchOutput Output { get; }
}
